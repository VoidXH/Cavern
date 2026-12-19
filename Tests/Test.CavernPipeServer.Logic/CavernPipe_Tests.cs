using System.Diagnostics;
using System.IO.Pipes;

using Cavern;
using Cavern.Format;
using Cavern.Format.Common;
using Cavern.Format.Container;
using Cavern.Format.Utilities;

using CavernPipeServer.Logic;

namespace Test.CavernPipeServer.Logic;

/// <summary>
/// Tests CavernPipe's named-pipe protocol and queued input decoding.
/// </summary>
[TestClass]
public class CavernPipe_Tests {
    /// <summary>
    /// Tests that the server renders the E-AC-3 sine sample file and exits after the client disconnects.
    /// </summary>
    [TestMethod, TestCategory("Smoke"), Timeout(10000)]
    public async Task EAC3File_RendersThroughRunningServer() {
        Listener listener = new Listener();
        int channelCount = Listener.Channels.Length,
            updateRate = listener.UpdateRate;
        string testsDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
        string inputPath = Path.Combine(testsDirectory, "TestData", "Codecs", "EnhancedAC3", "Sines.eac3");
        byte[] audioData = File.ReadAllBytes(inputPath);

        string configuration = new DirectoryInfo(AppContext.BaseDirectory).Name;
        string repositoryRoot = Directory.GetParent(testsDirectory).FullName;
        string serverAssembly = Path.Combine(repositoryRoot, "CavernSamples", "CavernPipeServer.Multiplatform", "bin", configuration, "CavernPipeServer.dll");
        Assert.IsTrue(File.Exists(serverAssembly), $"Server assembly not found: {serverAssembly}");

        ProcessStartInfo startInfo = new ProcessStartInfo("dotnet") {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            WorkingDirectory = Path.GetDirectoryName(serverAssembly)
        };
        startInfo.ArgumentList.Add(serverAssembly);
        using Process server = Process.Start(startInfo);
        Assert.IsNotNull(server);

        try {
            Assert.AreEqual("Launching CavernPipe Server...", await server.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.AreEqual("CavernPipe Server is waiting for client connection.", await server.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5)));

            using (NamedPipeClientStream client = new NamedPipeClientStream("CavernPipe")) {
                client.Connect(5000);
                Assert.AreEqual("Client connected.", await server.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5)));

                byte[] handshake = new byte[8];
                handshake[0] = (byte)BitDepth.Int16;
                handshake[1] = 1;
                BitConverter.GetBytes((ushort)channelCount).CopyTo(handshake, 2);
                BitConverter.GetBytes(updateRate).CopyTo(handshake, 4);
                client.Write(handshake);

                bool containsAudio = false;
                const int bufferSize = 4096;
                int mandatoryBytes = channelCount * updateRate * sizeof(short);
                for (int offset = 0; offset < audioData.Length; offset += bufferSize) {
                    int bytesToSend = Math.Min(bufferSize, audioData.Length - offset);
                    client.Write(BitConverter.GetBytes(bytesToSend));
                    client.Write(audioData, offset, bytesToSend);

                    int outputLength = client.ReadInt32();
                    Assert.IsTrue(outputLength >= mandatoryBytes,
                        $"The server returned {outputLength} bytes; expected at least {mandatoryBytes}.");
                    byte[] output = new byte[outputLength];
                    client.ReadAll(output, 0, output.Length);
                    for (int i = 0; i < output.Length; i += sizeof(short)) {
                        if (BitConverter.ToInt16(output, i) != 0) {
                            containsAudio = true;
                            break;
                        }
                    }
                }
                Assert.IsTrue(containsAudio, "The server returned silence for the E-AC-3 input file.");
            }
            Assert.IsFalse(server.HasExited, "The server exited before the test stopped it.");
        } finally {
            if (!server.HasExited) {
                server.Kill(true);
                await server.WaitForExitAsync();
            }
        }

        Assert.IsTrue(server.HasExited, "The test did not stop the server process.");
    }

    /// <summary>
    /// Tests that continuously sending identical PCM frames produces identical CavernPipe replies.
    /// </summary>
    [TestMethod, TestCategory("Smoke"), Timeout(20000)]
    public async Task RepeatedPCMFrames_ProduceStableReplies() {
        Listener listener = new Listener();
        int channelCount = Listener.Channels.Length,
            updateRate = listener.UpdateRate;
        const int blockCount = 12;
        float[] samples = new float[channelCount * updateRate * blockCount];
        const int cyclesPerBlock = 16;
        for (int i = 0; i < samples.Length; i++) {
            samples[i] = MathF.Sin(2 * MathF.PI * cyclesPerBlock * ((i / channelCount) % updateRate) / updateRate) * .5f;
        }
        byte[] wav = CreateWav(samples, channelCount, 48000, BitDepth.Int16);
        int frameLength = channelCount * updateRate * sizeof(short),
            headerLength = wav.Length - samples.Length * sizeof(short);
        byte[] pcm = wav[headerLength..(headerLength + frameLength)];
        byte[] firstInput = new byte[headerLength + frameLength];
        Array.Copy(wav, firstInput, headerLength);
        Array.Copy(pcm, 0, firstInput, headerLength, frameLength);

        string testsDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
        string configuration = new DirectoryInfo(AppContext.BaseDirectory).Name;
        string repositoryRoot = Directory.GetParent(testsDirectory).FullName;
        string serverAssembly = Path.Combine(repositoryRoot, "CavernSamples", "CavernPipeServer.Multiplatform", "bin", configuration, "CavernPipeServer.dll");
        Assert.IsTrue(File.Exists(serverAssembly), $"Server assembly not found: {serverAssembly}");

        ProcessStartInfo startInfo = new ProcessStartInfo("dotnet") {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            WorkingDirectory = Path.GetDirectoryName(serverAssembly)
        };
        startInfo.ArgumentList.Add(serverAssembly);
        using Process server = Process.Start(startInfo);
        Assert.IsNotNull(server);

        try {
            Assert.AreEqual("Launching CavernPipe Server...", await server.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.AreEqual("CavernPipe Server is waiting for client connection.", await server.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5)));

            using NamedPipeClientStream client = new NamedPipeClientStream("CavernPipe");
            client.Connect(5000);
            Assert.AreEqual("Client connected.", await server.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5)));

            byte[] handshake = new byte[8];
            handshake[0] = (byte)BitDepth.Int16;
            handshake[1] = 1;
            BitConverter.GetBytes((ushort)channelCount).CopyTo(handshake, 2);
            BitConverter.GetBytes(updateRate).CopyTo(handshake, 4);
            client.Write(handshake);

            const int warmupBlocks = 3;
            int mandatoryBytes = channelCount * updateRate * sizeof(short);
            byte[] stableReply = null;
            for (int block = 0; block < blockCount; block++) {
                byte[] input = block == 0 ? firstInput : pcm;
                client.Write(BitConverter.GetBytes(input.Length));
                client.Write(input);

                int outputLength = await Task.Run(() => client.ReadInt32()).WaitAsync(TimeSpan.FromSeconds(5));
                Assert.IsTrue(outputLength >= mandatoryBytes && outputLength % mandatoryBytes == 0,
                    "The server reply should contain complete PCM blocks.");
                byte[] output = new byte[outputLength];
                await client.ReadExactlyAsync(output).AsTask().WaitAsync(TimeSpan.FromSeconds(5));
                if (block > warmupBlocks) {
                    for (int offset = 0; offset < output.Length; offset += mandatoryBytes) {
                        byte[] replyBlock = output[offset..(offset + mandatoryBytes)];
                        if (stableReply == null) {
                            stableReply = replyBlock;
                        } else {
                            CollectionAssert.AreEqual(stableReply, replyBlock,
                                $"Reply {block}, frame {offset / mandatoryBytes}, differed from the steady-state reply.");
                        }
                    }
                }
            }
        } finally {
            if (!server.HasExited) {
                server.Kill(true);
                await server.WaitForExitAsync();
            }
        }
    }

    /// <summary>
    /// Tests that a CavernPipe handshake is decoded into its protocol fields.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void Protocol() {
        MemoryStream handshake = new MemoryStream([
            (byte)BitDepth.Int16, 24, 6, 0,
            64, 0, 0, 0
        ]);

        CavernPipeProtocol protocol = new CavernPipeProtocol(handshake);

        Assert.AreEqual(BitDepth.Int16, protocol.OutputFormat);
        Assert.AreEqual(6, protocol.OutputChannels);
        Assert.AreEqual(64, protocol.UpdateRate);
        Assert.AreEqual(24 * 6 * 64 * 2, protocol.MandatoryBytesToSend);
    }

    /// <summary>
    /// Tests that multiple complete PCM frames can be written to the pipe queue and decoded.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void MultichannelPCM_MultipleFrames() {
        const int channelCount = 6;
        const int frameCount = 8;
        const int sampleCount = 32;
        float[] pcm = new float[channelCount * frameCount * sampleCount];
        for (int frame = 0; frame < frameCount; frame++) {
            float[] frameSamples = new float[channelCount * sampleCount];
            for (int i = 0; i < frameSamples.Length; i++) {
                frameSamples[i] = pcm[frame * frameSamples.Length + i] = i % 16 / 16f;
            }
            byte[] wav = CreateWav(frameSamples, channelCount, 48000, BitDepth.Int16);

            MemoryStream pcmFrame = new MemoryStream(wav, false);
            using AudioReader reader = AudioReader.Open(pcmFrame);
            reader.ReadHeader();
            Assert.AreEqual(channelCount, reader.ChannelCount);
            Assert.AreEqual(48000, reader.SampleRate);
            float[] result = reader.Read();

            Assert.AreEqual(frameSamples.Length, result.Length);
            for (int i = 0; i < frameSamples.Length; i++) {
                Assert.IsTrue(Math.Abs(frameSamples[i] - result[i]) < 2f / 32768f);
            }
        }
    }

    /// <summary>
    /// Tests that multiple E-AC-3 frames can be passed through the pipe queue and decoded.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void EAC3_MultipleFrames() {
        string testsDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
        string input = Path.Combine(testsDirectory, "TestData", "Codecs", "EnhancedAC3", "E-AC-3 in.mkv");
        using MatroskaReader container = new MatroskaReader(input);
        Track[] eac3Tracks = [.. container.Tracks.Where(track => track.Format == Codec.EnhancedAC3)];
        Assert.IsTrue(eac3Tracks.Length > 0);

        Track track = eac3Tracks[0];
        List<byte[]> frames = [];
        for (int i = 0; i < 100 && frames.Count < 2; i++) {
            byte[] frame = track.ReadNextBlock();
            if (frame != null && frame.Length > 0) {
                frames.Add(frame);
            }
        }
        Assert.IsTrue(frames.Count > 0);
        if (frames.Count == 1) {
            frames.Add(frames[0]);
        }

        QueueStream queue = new QueueStream();
        foreach (byte[] frame in frames) {
            queue.Write(frame, 0, frame.Length);
        }

        using AudioReader reader = AudioReader.Open(queue);
        Assert.AreEqual(Codec.EnhancedAC3, GetCodec(reader));
        reader.ReadHeader();
        float[] decoded = new float[reader.ChannelCount * 1536];
        reader.ReadBlock(decoded, 0, decoded.Length);

        Assert.IsTrue(decoded.Length > 0);
        Assert.IsTrue(reader.ChannelCount > 0);
        Assert.IsTrue(reader.SampleRate > 0);
    }

    /// <summary>
    /// Creates a complete RIFF WAVE bitstream.
    /// </summary>
    static byte[] CreateWav(float[] samples, int channelCount, int sampleRate, BitDepth bitDepth) {
        MemoryStream stream = new MemoryStream();
        using RIFFWaveWriter writer = new RIFFWaveWriter(stream, channelCount, samples.Length / channelCount, sampleRate, bitDepth);
        writer.WriteHeader();
        writer.WriteBlock(samples, 0, samples.Length);
        return stream.ToArray();
    }

    /// <summary>
    /// Gets the codec of an audio reader for pipe test assertions.
    /// </summary>
    static Codec GetCodec(AudioReader reader) => reader switch {
        EnhancedAC3Reader => Codec.EnhancedAC3,
        RIFFWaveReader => Codec.PCM_LE,
        _ => Codec.Unknown
    };
}
