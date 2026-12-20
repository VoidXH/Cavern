using Cavern.Channels;
using Cavern.Format;
using Cavern.Utilities;
using Cavern.Format.Utilities.Downmixing;

using VoidX.WPF.FFmpeg;

namespace EnhancedAC3Merger.Logic;

/// <summary>
/// Performs the actual E-AC-3 merging process from decoded input files.
/// </summary>
public static class EAC3MergingProc {
    /// <summary>
    /// A single channel of an output stream, pointing to a channel of an input file.
    /// </summary>
    /// <param name="FileIndex">Index of the input file in the files array passed to <see cref="Process"/>.</param>
    /// <param name="ChannelIndex">Index of the channel in the input file.</param>
    /// <param name="TargetChannel">The E-AC-3 channel this output channel maps to.</param>
    public sealed record ChannelSource(int FileIndex, int ChannelIndex, ReferenceChannel TargetChannel);

    /// <summary>
    /// Perform the merging process.
    /// </summary>
    /// <param name="files">The opened input files to read the channels from. This method takes ownership and disposes them.</param>
    /// <param name="channels">All available input channels and their target positions.</param>
    /// <param name="fileName">Path of the resulting E-AC-3 file.</param>
    /// <param name="progress">Reports the progress of the process from 0 to 1.</param>
    /// <param name="ffmpeg">The FFmpeg runner used to encode the intermediate WAV files to E-AC-3.</param>
    public static void Process(AudioReader[] files, ChannelSource[] channels, string fileName, Action<double> progress, FFmpeg ffmpeg) =>
        Process(files, channels, fileName, progress, ffmpeg, false);

    /// <summary>
    /// Perform the merging process.
    /// </summary>
    /// <param name="files">The opened input files to read the channels from. This method takes ownership and disposes them.</param>
    /// <param name="channels">All available input channels and their target positions.</param>
    /// <param name="fileName">Path of the resulting E-AC-3 file.</param>
    /// <param name="progress">Reports the progress of the process from 0 to 1.</param>
    /// <param name="ffmpeg">The FFmpeg runner used to encode the intermediate WAV files to E-AC-3.</param>
    /// <param name="keepTempFiles">If true, the intermediate WAV files are not deleted after merging.</param>
    public static void Process(AudioReader[] files, ChannelSource[] channels, string fileName, Action<double> progress, FFmpeg ffmpeg, bool keepTempFiles) {
        progress(0);
        ChannelSource[][] streams = GetStreams(channels);
        (long length, int sampleRate) = PrepareFiles(files);
        float[][][] channelCache = CreateChannelCache(files);

        // Create outputs
        string baseOutputName = fileName[..fileName.LastIndexOf('.')];
        string[] outputFiles = new string[streams.Length];
        AudioWriter[] outputs = new AudioWriter[streams.Length];
        for (int i = 0; i < outputs.Length; i++) {
            outputFiles[i] = $"{baseOutputName} {i}.wav";
            outputs[i] = AudioWriter.Create(outputFiles[i], streams[i].Length, length, sampleRate, BitDepth.Int24);
            outputs[i].WriteHeader();
        }

        long position = 0;
        double progressScale = .25 / length;
        while (position < length) {
            if ((position & 0xFFFF) == 0) {
                progress(position * progressScale);
            }
            long samplesThisFrame = length - position;
            if (samplesThisFrame > bufferSize) {
                samplesThisFrame = bufferSize;
            }

            // Read the last samples from each stream
            for (int i = 0; i < files.Length; i++) {
                files[i].ReadBlock(channelCache[i], 0, samplesThisFrame);
            }

            // Remix the channels and write them to the output files
            for (int i = 0; i < streams.Length; i++) {
                float[][] output = new float[streams[i].Length][];
                ChannelSource[] streamSource = streams[i];
                for (int j = 0; j < output.Length; j++) {
                    output[j] = channelCache[streamSource[j].FileIndex][streamSource[j].ChannelIndex];
                }
                outputs[i].WriteBlock(output, 0, samplesThisFrame);
            }

            position += bufferSize;
        }

        progress(.25);
        Stream[] finalSources = new Stream[outputs.Length];
        for (int i = 0; i < outputs.Length; i++) {
            outputs[i].Dispose();

            FFmpegConfigurator config = new() {
                OutputFile = $"{baseOutputName} {i}.ec3"
            };
            config.AddInputFile(outputFiles[i]);
            config.SetCodec(FFmpegStream.Audio, "eac3");
            if (streams[i].Length == 4) {
                config.AddArgument(new FFmpegArgument("-channel_coupling", "0"));
                config.AddArgument(new FFmpegArgument("-channel_layout", "4.0"));
            }
            config.SetOverwrite(true);

            ffmpeg.Launch(config.ToString());
            if (!keepTempFiles) {
                File.Delete(outputFiles[i]);
            }
            finalSources[i] = File.OpenRead(config.OutputFile);
        }

        ReferenceChannel[] layout = GetLayout(streams);
        Cavern.Format.Transcoders.EnhancedAC3Merger merger = new(finalSources, layout, fileName);
        merger.ProcessFrame(); // Only slow down for checking consistency in the first frame - exceptions that would happen will be here too

        position = 1536;
        progressScale = .75 / length;
        while (!merger.ProcessFrame()) {
            if ((position & 0xFFFF) == 0) {
                progress(.25 + position * progressScale);
            }
            position += 1536;
        }

        for (int i = 0; i < outputs.Length; i++) {
            finalSources[i].Close();
            if (!keepTempFiles) {
                File.Delete($"{baseOutputName} {i}.ec3");
            }
        }
        for (int i = 0; i < files.Length; i++) {
            files[i].Dispose();
        }
        progress(1);
    }

    /// <summary>
    /// Selects the input channels for every Enhanced AC-3 primary bed and override stream.
    /// </summary>
    /// <param name="layout">All available input channels and their target positions.</param>
    /// <returns>Each output stream and the input channels it contains.</returns>
    static ChannelSource[][] GetStreams(ChannelSource[] layout) {
        ReferenceChannel[][] steps = new EnhancedAC3DownmixStepsCreator().GetResultingSteps(layout.SelectArray(source => source.TargetChannel));
        ChannelSource[][] streams = new ChannelSource[steps.Length][];
        for (int i = 0; i < steps.Length; i++) {
            streams[i] = new ChannelSource[steps[i].Length];
            for (int j = 0; j < steps[i].Length; j++) {
                ChannelSource source = Array.Find(layout, candidate => candidate.TargetChannel == steps[i][j]) ??
                    throw new InvalidOperationException($"The {steps[i][j]} channel is missing from the merge.");
                streams[i][j] = source;
            }
        }
        return streams;
    }

    /// <summary>
    /// Create caches for each input file's each channel.
    /// </summary>
    /// <param name="files">The input files to create the caches for.</param>
    /// <remarks>The header of the files must be read beforehand.</remarks>
    static float[][][] CreateChannelCache(AudioReader[] files) {
        float[][][] result = new float[files.Length][][];
        for (int i = 0; i < files.Length; i++) {
            float[][] fileCache = result[i] = new float[files[i].ChannelCount][];
            for (int j = 0; j < fileCache.Length; j++) {
                fileCache[j] = new float[bufferSize];
            }
        }
        return result;
    }

    /// <summary>
    /// Get the complete target layout in E-AC-3's channel mapping order.
    /// </summary>
    /// <param name="streams">The output streams to get the layout of.</param>
    static ReferenceChannel[] GetLayout(ChannelSource[][] streams) {
        ReferenceChannel[] layout = streams.SelectMany(x => x).SelectArray(x => x.TargetChannel);
        if (streams[0].Length > 4) { // E-AC-3 has the non-standard LCR order
            layout[1] = ReferenceChannel.FrontCenter;
            layout[2] = ReferenceChannel.FrontRight;
            if (streams[0].Length == 6) { // LFE location is also different
                layout[3] = ReferenceChannel.SideLeft;
                layout[4] = ReferenceChannel.SideRight;
                layout[5] = ReferenceChannel.ScreenLFE;
            }
        }
        return layout;
    }

    /// <summary>
    /// Read the headers of the opened files. Get their length and sample rate if they match, and throw if they don't.
    /// </summary>
    /// <param name="files">The input files to read the headers of.</param>
    /// <returns>The length in samples and the sample rate shared by all the files.</returns>
    static (long length, int sampleRate) PrepareFiles(AudioReader[] files) {
        files[0].ReadHeader();
        long length = files[0].Length;
        int sampleRate = files[0].SampleRate;
        for (int i = 1; i < files.Length; i++) {
            files[i].ReadHeader();
            if (files[i].SampleRate != sampleRate) {
                DisposeAll(files);
                throw new InvalidOperationException("The sample rate of the input files does not match.");
            }
            if (files[i].Length != length) {
                DisposeAll(files);
                throw new InvalidOperationException("The length of the input files does not match.");
            }
        }
        return (length, sampleRate);
    }

    /// <summary>
    /// Dispose all the input files.
    /// </summary>
    /// <param name="files">The files to dispose.</param>
    static void DisposeAll(AudioReader[] files) {
        for (int i = 0; i < files.Length; i++) {
            files[i].Dispose();
        }
    }

    /// <summary>
    /// Number of samples per channel to read and write in each frame.
    /// </summary>
    const long bufferSize = 16384;
}
