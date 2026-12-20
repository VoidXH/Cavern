using Cavern.Channels;
using Cavern.Format;
using Cavern.Format.Renderers;

using EnhancedAC3Merger.Logic;

using VoidX.WPF.FFmpeg;

namespace Test.EnhancedAC3Merger.Logic;

/// <summary>
/// Tests the Enhanced AC-3 merger workflow.
/// </summary>
[TestClass]
public class EnhancedAC3Merger_Tests {
    /// <summary>
    /// Tests exporting the 5.1.2 front fixture and decoding the resulting Enhanced AC-3 file.
    /// </summary>
    [TestMethod, Timeout(30000)]
    public void Process_512Front_CreatesPlayableOutput() {
        FFmpeg ffmpeg = new();
        ffmpeg.CheckFFmpeg();
        if (!ffmpeg.Found) {
            Assert.Inconclusive("FFmpeg is required for this integration test.");
        }

        string testData = Path.Combine(
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..")),
            "TestData");
        string inputPath = Path.Combine(testData, "Codecs", "ADM BWF", "5.1.2 Front Dirac-delta.wav");
        string outputPath = Path.Combine(Path.GetTempPath(), $"Cavern-512-front-{Guid.NewGuid():N}.ec3");
        string baseName = outputPath[..outputPath.LastIndexOf('.')];

        try {
            long[] inputPeaks = VerifyInputFixture(inputPath);
            CreateMergedFiles(inputPath, outputPath, ffmpeg);
            CheckIntermediateComponents(baseName, inputPeaks);
            CheckFinalFile(outputPath, inputPeaks);
        } finally {
            Cleanup(outputPath, baseName);
        }
    }

    /// <summary>
    /// Verifies the input fixture has 8 channels, each with a single Dirac-delta impulse at sample 10 * channel and silence elsewhere.
    /// </summary>
    /// <param name="inputPath">Path of the input fixture WAV file.</param>
    /// <returns>The impulse position of each input channel.</returns>
    static long[] VerifyInputFixture(string inputPath) {
        long[] inputPeaks = [];
        using AudioReader fixture = AudioReader.Open(inputPath);
        fixture.ReadHeader();
        Assert.AreEqual(8, fixture.ChannelCount);
        inputPeaks = new long[fixture.ChannelCount];
        float[][] impulses = new float[fixture.ChannelCount][];
        for (int channel = 0; channel < impulses.Length; channel++) {
            impulses[channel] = new float[80];
        }
        fixture.ReadBlock(impulses, 0, impulses[0].Length);
        for (int channel = 0; channel < impulses.Length; channel++) {
            inputPeaks[channel] = 10 * channel;
            Assert.AreEqual(1, impulses[channel][10 * channel],
                $"Fixture channel {channel} should contain its Dirac-delta at sample {10 * channel}.");
            for (int sample = 0; sample < impulses[channel].Length; sample++) {
                if (sample != 10 * channel) {
                    Assert.AreEqual(0, impulses[channel][sample],
                        $"Fixture channel {channel} should be silent at sample {sample}.");
                }
            }
        }
        return inputPeaks;
    }

    /// <summary>
    /// Runs the Enhanced AC-3 merger to create the output file and intermediate files.
    /// </summary>
    /// <param name="inputPath">Path of the input fixture WAV file.</param>
    /// <param name="outputPath">Path of the output Enhanced AC-3 file.</param>
    /// <param name="ffmpeg">The FFmpeg runner.</param>
    static void CreateMergedFiles(string inputPath, string outputPath, FFmpeg ffmpeg) {
        AudioReader[] files = [AudioReader.Open(inputPath)];
        EAC3MergingProc.ChannelSource[] fullLayout = [
            new(0, 0, ReferenceChannel.FrontLeft),
            new(0, 1, ReferenceChannel.FrontRight),
            new(0, 2, ReferenceChannel.FrontCenter),
            new(0, 3, ReferenceChannel.ScreenLFE),
            new(0, 4, ReferenceChannel.SideLeft),
            new(0, 5, ReferenceChannel.SideRight),
            new(0, 6, ReferenceChannel.TopFrontLeft),
            new(0, 7, ReferenceChannel.TopFrontRight)
        ];

        EAC3MergingProc.Process(files, fullLayout, outputPath, _ => { }, ffmpeg, true);

        Assert.IsTrue(File.Exists(outputPath), "The merger did not create an output file.");
        Assert.IsTrue(new FileInfo(outputPath).Length > 0, "The merger created an empty output file.");
    }

    /// <summary>
    /// Verifies the intermediate bed and top WAV files have the expected channels and each channel contains only its own impulse (no crosstalk).
    /// </summary>
    /// <param name="baseName">Base name of the output file (without extension).</param>
    /// <param name="inputPeaks">The impulse position of each input channel.</param>
    static void CheckIntermediateComponents(string baseName, long[] inputPeaks) {
        // Verify the intermediate bed WAV: 6 channels [FL, FR, C, LFE, SL, SR], each with only its own impulse (no crosstalk).
        ReferenceChannel[] bedChannels = [
            ReferenceChannel.FrontLeft,
            ReferenceChannel.FrontRight,
            ReferenceChannel.FrontCenter,
            ReferenceChannel.ScreenLFE,
            ReferenceChannel.SideLeft,
            ReferenceChannel.SideRight
        ];
        long[] bedPeaks = [inputPeaks[0], inputPeaks[1], inputPeaks[2], inputPeaks[3], inputPeaks[4], inputPeaks[5]];
        VerifyIntermediateFile($"{baseName} 0.wav", bedChannels, bedPeaks, "bed");

        // Verify the intermediate top WAV: 4 channels [FL, TFL, FR, TFR] in pair order, each with only its own impulse (no crosstalk).
        ReferenceChannel[] topChannels = [
            ReferenceChannel.FrontLeft,
            ReferenceChannel.TopFrontLeft,
            ReferenceChannel.FrontRight,
            ReferenceChannel.TopFrontRight
        ];
        long[] topPeaks = [inputPeaks[0], inputPeaks[6], inputPeaks[1], inputPeaks[7]];
        VerifyIntermediateFile($"{baseName} 1.wav", topChannels, topPeaks, "top");

        Console.WriteLine("Intermediate files (bed and top WAV) are created correctly with no crosstalk.");
    }

    /// <summary>
    /// Verifies the final Enhanced AC-3 file has the correct channel order and each channel contains only its own impulse (no swapped channels).
    /// </summary>
    /// <param name="outputPath">Path of the output Enhanced AC-3 file.</param>
    /// <param name="inputPeaks">The impulse position of each input channel.</param>
    static void CheckFinalFile(string outputPath, long[] inputPeaks) {
        using AudioReader reader = AudioReader.Open(outputPath);
        reader.ReadHeader();
        Assert.AreEqual(8, reader.ChannelCount);

        long length = Math.Min(reader.Length, 1536);
        if (length > 0) {
            float[][] output = new float[reader.ChannelCount][];
            for (int channel = 0; channel < output.Length; channel++) {
                output[channel] = new float[length];
            }
            reader.ReadBlock(output, 0, length);

            EnhancedAC3Renderer renderer = (EnhancedAC3Renderer)reader.GetRenderer();
            ReferenceChannel[] channels = renderer.GetChannels();
            ReferenceChannel[] expected = [
                ReferenceChannel.FrontLeft,
                ReferenceChannel.FrontRight,
                ReferenceChannel.FrontCenter,
                ReferenceChannel.ScreenLFE,
                ReferenceChannel.SideLeft,
                ReferenceChannel.SideRight,
                ReferenceChannel.TopFrontLeft,
                ReferenceChannel.TopFrontRight
            ];
            CollectionAssert.AreEqual(expected, channels);

            long[] outputPeaks = new long[channels.Length];
            for (int channel = 0; channel < channels.Length; channel++) {
                long peakPosition = 0;
                float peakMagnitude = Math.Abs(output[channel][0]);
                for (long sample = 1; sample < length; sample++) {
                    float magnitude = Math.Abs(output[channel][sample]);
                    if (magnitude > peakMagnitude) {
                        peakMagnitude = magnitude;
                        peakPosition = sample;
                    }
                }
                outputPeaks[channel] = peakPosition;
                for (long sample = 0; sample < length; sample++) {
                    if (Math.Abs(sample - peakPosition) <= 5) {
                        continue; // 5-sample window around the impulse absorbs codec ringing.
                    }
                    Assert.IsTrue(Math.Abs(output[channel][sample]) < .1f,
                        $"{channels[channel]} has a non-impulse sample of {output[channel][sample]} at {sample}, expected near zero.");
                }
            }

            long offset = outputPeaks[0] - inputPeaks[0];
            for (int channel = 0; channel < channels.Length; channel++) {
                if (channels[channel] == ReferenceChannel.ScreenLFE) {
                    continue; // LFE is heavily processed by the codec; its impulse shift is expected.
                }
                long expectedPosition = inputPeaks[channel] + offset;
                long actualPosition = outputPeaks[channel];
                if (channels[channel].IsHeight()) {
                    Assert.IsTrue(Math.Abs(actualPosition - expectedPosition) <= 1,
                        $"{channels[channel]} impulse peaked at sample {actualPosition}, expected within 1 sample of {expectedPosition}.");
                } else {
                    Assert.AreEqual(expectedPosition, actualPosition,
                        $"{channels[channel]} impulse peaked at sample {actualPosition}, expected exactly at sample {expectedPosition}.");
                }
            }

            Console.WriteLine("Final Enhanced AC-3 file has correct channel order with no swapped channels.");
        }
    }

    /// <summary>
    /// Deletes all temporary files created by the merger.
    /// </summary>
    /// <param name="outputPath">Path of the output Enhanced AC-3 file.</param>
    /// <param name="baseName">Base name of the output file (without extension).</param>
    static void Cleanup(string outputPath, string baseName) {
        DeleteFile(outputPath);
        DeleteFile($"{baseName} 0.wav");
        DeleteFile($"{baseName} 0.ec3");
        DeleteFile($"{baseName} 1.wav");
        DeleteFile($"{baseName} 1.ec3");
    }

    /// <summary>
    /// Verifies an intermediate WAV file has the expected channels and each channel contains only its own impulse (no crosstalk).
    /// </summary>
    /// <param name="path">Path of the intermediate WAV file.</param>
    /// <param name="expectedChannels">The expected channel arrangement.</param>
    /// <param name="expectedPeaks">The expected impulse position for each output channel, in the same order as <paramref name="expectedChannels"/>.</param>
    /// <param name="label">A label describing the file (bed or top) for assertion messages.</param>
    static void VerifyIntermediateFile(string path, ReferenceChannel[] expectedChannels, long[] expectedPeaks, string label) {
        Assert.IsTrue(File.Exists(path), $"The {label} intermediate WAV file was not created.");

        using AudioReader reader = AudioReader.Open(path);
        reader.ReadHeader();
        Assert.AreEqual(expectedChannels.Length, reader.ChannelCount,
            $"The {label} intermediate WAV file should have {expectedChannels.Length} channels.");

        long length = Math.Min(reader.Length, 1536);
        float[][] data = new float[reader.ChannelCount][];
        for (int channel = 0; channel < data.Length; channel++) {
            data[channel] = new float[length];
        }
        reader.ReadBlock(data, 0, length);

        for (int channel = 0; channel < expectedChannels.Length; channel++) {
            ReferenceChannel expectedChannel = expectedChannels[channel];
            long expectedPeak = expectedPeaks[channel];

            long peakPosition = 0;
            float peakMagnitude = Math.Abs(data[channel][0]);
            for (long sample = 1; sample < length; sample++) {
                float magnitude = Math.Abs(data[channel][sample]);
                if (magnitude > peakMagnitude) {
                    peakMagnitude = magnitude;
                    peakPosition = sample;
                }
            }

            Assert.AreEqual(expectedPeak, peakPosition,
                $"The {label} intermediate WAV {expectedChannel} channel impulse should peak at sample {expectedPeak}, but peaked at {peakPosition}.");

            for (long sample = 0; sample < length; sample++) {
                if (sample == expectedPeak) {
                    continue;
                }
                Assert.AreEqual(0, data[channel][sample],
                    $"The {label} intermediate WAV {expectedChannel} channel has crosstalk: non-zero sample {data[channel][sample]} at {sample}.");
            }
        }

        Console.WriteLine($"The {label} intermediate WAV file has correct channels with no crosstalk.");
    }

    /// <summary>
    /// Deletes a temporary file, allowing briefly for Windows file handles to close.
    /// </summary>
    /// <param name="path">File to delete.</param>
    static void DeleteFile(string path) {
        if (!File.Exists(path)) {
            return;
        }
        for (int attempt = 0; attempt < 10; attempt++) {
            try {
                File.Delete(path);
                return;
            } catch (IOException) {
                Thread.Sleep(25);
            } catch (UnauthorizedAccessException) {
                Thread.Sleep(25);
            }
        }
        try {
            File.Delete(path);
        } catch (IOException) {
        } catch (UnauthorizedAccessException) {
        }
    }
}
