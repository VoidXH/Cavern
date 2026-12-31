using System.Diagnostics;
using System.IO.Compression;

using Cavern.Format;
using Cavern.Format.Common;
using Cavern.Format.Exceptions;
using Cavern.Format.Renderers;
using Cavern.Utilities;

using Cavernize.Logic.CavernSettings;
using Cavernize.Logic.Exceptions;
using Cavernize.Logic.Language;
using Cavernize.Logic.Models;
using VoidX.WPF;

namespace Cavernize.Logic.External;

/// <summary>
/// Render MLP tracks with truehdd by piping the track to it, then loading its decoded output to Cavern.
/// </summary>
public class Truehdd : ExternalConverter {
    /// <summary>
    /// The DAMF track after truehdd's run.
    /// </summary>
    CavernizeTrack track;

    /// <summary>
    /// Base path for truehdd's decoded output.
    /// </summary>
    string tempTrack;

    /// <summary>
    /// Where to save the truehdd zip file.
    /// </summary>
    string cacheZip;

    /// <summary>
    /// If this folder exists, truehdd was properly downloaded and unpacked.
    /// </summary>
    string unpackDir;

    /// <summary>
    /// Save the downloaded truehdd version to this file so it can be checked later.
    /// </summary>
    string versionFile;

    /// <summary>
    /// Translations for user feedback.
    /// </summary>
    readonly ExternalConverterStrings language = new();

    /// <summary>
    /// Send a TrueHD track to truehdd's standard input without creating an intermediate input file.
    /// </summary>
    /// <param name="source">Track containing the encoded TrueHD data</param>
    /// <param name="output">truehdd's standard input stream</param>
    static void PipeInput(CavernizeTrack source, Stream output) {
        try {
            if (source.Track != null) {
                source.Track.Source.Seek(0);
                while (source.Track.IsNextBlockAvailable()) {
                    output.Write(source.Track.ReadNextBlock());
                }
            } else {
                using FileStream input = File.OpenRead(source.Path);
                input.CopyTo(output);
            }
            output.Flush();
        } finally {
            output.Dispose();
        }
    }

    /// <inheritdoc/>
    public override void PrepareOnUI() {
        versionFile = Path.Combine(cavernizeData, "truehdd.version");
        unpackDir = Path.Combine(cavernizeData, "truehdd");
        if (File.Exists(versionFile)) {
            return;
        }
        cacheZip = Path.Combine(cavernizeData, "truehdd.zip");

        UpdateStatusMessage(language["LicFe"]);
        string licence = HTTP.GET(licenceUrl) ?? throw new NetworkException(string.Format(language["LicFa"], "truehdd"));
        UpdateStatusMessage(language["LisWa"]);
        LicenceDisplay.SetDescription(string.Format(language["LicNe"], "truehdd", "Meridian Lossless Packing"));
        LicenceDisplay.SetLicenceText(licence);
        if (!LicenceDisplay.Prompt()) {
            throw new OperationCanceledException(language["LicCa"]);
        }
    }

    /// <summary>
    /// Decode the <paramref name="source"/> track with truehdd and load its output for rendering.
    /// </summary>
    public override CavernizeTrack Convert(CavernizeTrack source) {
        Download(); // Convert can only be called after the licence was accepted

        if (source.Codec != Codec.TrueHD) {
            throw new CodecNotFoundException(Codec.TrueHD);
        }

        string folder = Path.GetDirectoryName(source.Path) ?? Path.GetTempPath();
        tempTrack = Path.Combine(folder, tempFile);

        UpdateStatusMessage(string.Format(language["PrgCo"], "truehdd"));
        ProcessStartInfo truehdd = new() {
            FileName = Path.Combine(unpackDir, "truehdd.exe"),
            WorkingDirectory = unpackDir,
            RedirectStandardInput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        truehdd.ArgumentList.Add("decode");
        truehdd.ArgumentList.Add("--progress");
        truehdd.ArgumentList.Add("-");
        truehdd.ArgumentList.Add("--output-path");
        truehdd.ArgumentList.Add(tempTrack);
        if (MeridianLosslessPackingRenderer.ForcedPresentation.HasValue) {
            truehdd.ArgumentList.Add("--presentation");
            truehdd.ArgumentList.Add(MeridianLosslessPackingRenderer.ForcedPresentation.Value.ToString());
        }

        using (Process runner = Process.Start(truehdd)) {
            Task<string> errorOutput = runner.StandardError.ReadToEndAsync();
            PipeInput(source, runner.StandardInput.BaseStream);
            runner.WaitForExit();
            string errors = errorOutput.GetAwaiter().GetResult();
            if (runner.ExitCode != 0) {
                throw new InvalidOperationException($"truehdd failed with exit code {runner.ExitCode}: {errors}");
            }
        }

        string atmosPath = tempTrack + ".atmos";
        AudioReader reader;
        Codec codec;
        if (File.Exists(atmosPath)) {
            reader = AudioReader.Open(atmosPath);
            codec = Codec.DAMF;
        } else {
            reader = AudioReader.Open(tempTrack + ".caf");
            codec = Codec.PCM_LE;
        }
        track = new CavernizeTrack(reader, codec, 0);
        return track;
    }

    /// <inheritdoc/>
    public override void Cleanup() {
        track?.Dispose();
        if (!RenderingSettings.KeepTempFiles) {
            QFile.DeleteIfExists(tempTrack + ".atmos");
            QFile.DeleteIfExists(tempTrack + ".atmos.audio");
            QFile.DeleteIfExists(tempTrack + ".atmos.metadata");
            QFile.DeleteIfExists(tempTrack + ".caf");
        }
    }

    /// <summary>
    /// Download the latest truehdd release from GitHub and unpack it to the <see cref="unpackDir"/>.
    /// </summary>
    void Download() {
        if (File.Exists(versionFile)) {
            return; // Already downloaded
        }

        Directory.CreateDirectory(cavernizeData);
        QFile.DeleteIfExists(cacheZip);
        if (Directory.Exists(unpackDir)) {
            Directory.Delete(unpackDir, true);
        }

        string downloading = string.Format(language["PrgDl"], "truehdd");
        UpdateStatusMessage(downloading);
        string zip;
        try {
            zip = Downloader.GetLatestGitHubVersion("truehdd/truehdd", version);
            Task downloader = Downloader.Download(zip, cacheZip,
                progress => UpdateStatusMessage($"{downloading} {progress:0.00%}"));
            downloader.Wait();
        } catch (Exception e) {
            throw new NetworkException($"{language["ErrNe"]}{Environment.NewLine}{e.Message}");
        }

        UpdateStatusMessage(string.Format(language["PrgEx"], "truehdd"));
        try {
            ZipFile.ExtractToDirectory(cacheZip, unpackDir);
            File.Delete(cacheZip);
        } catch (Exception e) {
            throw new NetworkException($"{language["ErrNe"]}{Environment.NewLine}{e.Message}");
        }

        File.WriteAllText(versionFile, zip);
    }

    /// <summary>
    /// Base name for temporary decoded output files.
    /// </summary>
    const string tempFile = "_extracted.thd";

    /// <summary>
    /// Where to fetch the truehdd licence from.
    /// </summary>
    const string licenceUrl = "https://raw.githubusercontent.com/truehdd/truehdd/refs/heads/main/LICENSE";

    /// <summary>
    /// Which release to download on this platform.
    /// </summary>
    const string version = "x86_64-pc-windows-msvc.zip";
}
