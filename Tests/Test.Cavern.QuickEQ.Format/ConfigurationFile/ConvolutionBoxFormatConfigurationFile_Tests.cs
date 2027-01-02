using Cavern.Channels;
using Cavern.Filters;
using Cavern.Filters.Utilities;
using Cavern.Format.ConfigurationFile;
using Cavern.Format.Exceptions;
using Cavern.Format.FilterSet;

using Test.Cavern.Consts;
using Test.Cavern.QuickEQ.Consts;

namespace Test.Cavern.QuickEQ.Format.ConfigurationFile {
    /// <summary>
    /// Tests the <see cref="ConvolutionBoxFormatConfigurationFile"/> class.
    /// </summary>
    [TestClass]
    public class ConvolutionBoxFormatConfigurationFile_Tests {
        /// <summary>
        /// Export a configuration file with a single convolution filter to Convolution Box Format and read it back.
        /// </summary>
        static void ConvolutionRoundTripManaged() {
            int sampleRate = 48000;
            float[] impulse = CreateImpulse(256, .1);
            ConvolutionBoxFormatConfigurationFile file = new ConvolutionBoxFormatConfigurationFile("Test", sampleRate, 2);
            file.InputChannels[0].root.AddBeforeChildren(new Convolver(impulse, sampleRate, 0));

            ConvolutionBoxFormatConfigurationFile readBack = RoundTrip(file);
            Assert.AreEqual(sampleRate, readBack.SampleRate);
            Assert.AreEqual(1, readBack.InputChannels.Length);

            FastConvolver convolver = FindConvolver(readBack.SplitPoints[0].Roots[0]);
            AssertImpulseClose(impulse, convolver.Impulse);
        }

        /// <summary>
        /// Export a configuration file with convolution filters on two channels to Convolution Box Format and read it back.
        /// </summary>
        static void MultiChannelConvolutionRoundTripManaged() {
            int sampleRate = 44100;
            float[] impulseLeft = CreateImpulse(128, .1);
            float[] impulseRight = CreateImpulse(128, .23);
            ConvolutionBoxFormatConfigurationFile file = new ConvolutionBoxFormatConfigurationFile("Test", sampleRate, 2);
            file.InputChannels[0].root.AddBeforeChildren(new Convolver(impulseLeft, sampleRate, 0));
            file.InputChannels[1].root.AddBeforeChildren(new Convolver(impulseRight, sampleRate, 0));

            ConvolutionBoxFormatConfigurationFile readBack = RoundTrip(file);
            Assert.AreEqual(sampleRate, readBack.SampleRate);
            Assert.AreEqual(2, readBack.InputChannels.Length);

            AssertImpulseClose(impulseLeft, FindConvolver(readBack.SplitPoints[0].Roots[0]).Impulse);
            AssertImpulseClose(impulseRight, FindConvolver(readBack.SplitPoints[0].Roots[1]).Impulse);
        }

        /// <summary>
        /// Export a configuration file that mixes one channel into another to Convolution Box Format and read it back.
        /// </summary>
        static void MatrixMixRoundTripManaged() {
            int sampleRate = 48000;
            ConvolutionBoxFormatConfigurationFile file = new ConvolutionBoxFormatConfigurationFile("Test", sampleRate, 2);
            // Mix channel 2 into channel 1's output, so channel 1's output node has two parents
            file.InputChannels[1].root.AddChild(file.InputChannels[0].root.Children[0]);

            ConvolutionBoxFormatConfigurationFile readBack = RoundTrip(file);
            Assert.AreEqual(sampleRate, readBack.SampleRate);
            Assert.AreEqual(2, readBack.InputChannels.Length);
            Assert.IsTrue(readBack.SplitPoints[0].Roots.MapGraph().Any(x => x.Parents.Count > 1),
                "The read back graph should contain the merge node created by the matrix entry.");
        }

        /// <summary>
        /// Export a configuration file with a non-default sample rate to Convolution Box Format and read it back.
        /// </summary>
        static void SampleRateRoundTripManaged() {
            foreach (int sampleRate in new int[] { 8000, 22050, 44100, 48000, 96000, 192000 }) {
                float[] impulse = CreateImpulse(128, .1);
                ConvolutionBoxFormatConfigurationFile file = new ConvolutionBoxFormatConfigurationFile("Test", sampleRate, 1);
                file.InputChannels[0].root.AddBeforeChildren(new Convolver(impulse, sampleRate, 0));

                ConvolutionBoxFormatConfigurationFile readBack = RoundTrip(file);
                Assert.AreEqual(sampleRate, readBack.SampleRate);
                AssertImpulseClose(impulse, FindConvolver(readBack.SplitPoints[0].Roots[0]).Impulse);
            }
        }

        /// <summary>
        /// Export a configuration file that mixes one channel into a convolved channel to Convolution Box Format and read it back.
        /// </summary>
        static void MatrixAndConvolutionCombinedManaged() {
            int sampleRate = 48000;
            float[] impulse = CreateImpulse(128, .1);
            ConvolutionBoxFormatConfigurationFile file = new ConvolutionBoxFormatConfigurationFile("Test", sampleRate, 2);
            IFilterGraphNode channelOneOutput = file.InputChannels[0].root.Children[0];
            file.InputChannels[0].root.AddBeforeChildren(new Convolver(impulse, sampleRate, 0));
            // Mix channel 2 into channel 1's output, which now sits after the convolution filter
            file.InputChannels[1].root.AddChild(channelOneOutput);

            ConvolutionBoxFormatConfigurationFile readBack = RoundTrip(file);
            Assert.AreEqual(sampleRate, readBack.SampleRate);
            Assert.AreEqual(2, readBack.InputChannels.Length);

            FastConvolver convolver = readBack.SplitPoints[0].Roots.MapGraph()
                .Select(x => x.Filter)
                .OfType<FastConvolver>()
                .Single();
            AssertImpulseClose(impulse, convolver.Impulse);
            Assert.IsTrue(readBack.SplitPoints[0].Roots.MapGraph().Any(x => x.Parents.Count > 1),
                "The read back graph should contain the merge node created by the matrix entry.");
        }

        /// <summary>
        /// Read a stream whose first bytes are not the Convolution Box Format sync word and expect a <see cref="SyncException"/>.
        /// </summary>
        static void InvalidSyncWordThrowsManaged() {
            using MemoryStream stream = new MemoryStream([1, 2, 3, 4, 5, 6, 7, 8]);
            Assert.ThrowsException<SyncException>(() => new ConvolutionBoxFormatConfigurationFile(stream, "Test"));
        }

        /// <summary>
        /// Export a configuration file that contains a gain filter and expect an <see cref="UnsupportedFilterException"/>.
        /// </summary>
        static void UnsupportedFilterThrowsManaged() {
            ConvolutionBoxFormatConfigurationFile file = new ConvolutionBoxFormatConfigurationFile("Test", 48000, 1);
            file.InputChannels[0].root.AddBeforeChildren(new Gain(6));
            using MemoryStream stream = new MemoryStream();
            Assert.ThrowsException<UnsupportedFilterException>(() => file.Export(stream));
        }

        /// <summary>
        /// Create a configuration file from a custom channel layout and verify its channels.
        /// </summary>
        static void LayoutConstructorManaged() {
            ReferenceChannel[] channels = [ReferenceChannel.FrontLeft, ReferenceChannel.FrontRight];
            ConvolutionBoxFormatConfigurationFile file = new ConvolutionBoxFormatConfigurationFile("Test", 48000, channels);
            Assert.AreEqual(48000, file.SampleRate);
            Assert.AreEqual(2, file.InputChannels.Length);
            for (int i = 0; i < channels.Length; i++) {
                Assert.AreEqual(channels[i].GetShortName(), file.InputChannels[i].name);
                InputChannel input = (InputChannel)file.InputChannels[i].root.Filter;
                Assert.AreEqual(channels[i], input.Channel);
                Assert.IsInstanceOfType(file.InputChannels[i].root.Children[0].Filter, typeof(OutputChannel));
            }
        }

        /// <summary>
        /// Convert a configuration file with a convolution filter to Convolution Box Format and verify the result.
        /// </summary>
        static void ConversionRoundTripManaged() {
            int sampleRate = 48000;
            float[] impulse = CreateImpulse(128, .1);
            ConvolutionBoxFormatConfigurationFile source = new ConvolutionBoxFormatConfigurationFile("Source", sampleRate, 1);
            source.InputChannels[0].root.AddBeforeChildren(new Convolver(impulse, sampleRate, 0));

            // Conversion with a custom convolution length
            ConvolutionBoxFormatConfigurationFile converted = new ConvolutionBoxFormatConfigurationFile(source, sampleRate, 256);
            Assert.AreEqual(sampleRate, converted.SampleRate);
            FindConvolver(converted.SplitPoints[0].Roots[0]);

            // The converted file should round-trip
            ConvolutionBoxFormatConfigurationFile readBack = RoundTrip(converted);
            Assert.AreEqual(sampleRate, readBack.SampleRate);
            FindConvolver(readBack.SplitPoints[0].Roots[0]);

            // Conversion with the default convolution length
            ConvolutionBoxFormatConfigurationFile convertedDefault = new ConvolutionBoxFormatConfigurationFile(source, sampleRate);
            Assert.AreEqual(sampleRate, convertedDefault.SampleRate);
            FindConvolver(convertedDefault.SplitPoints[0].Roots[0]);
        }

        /// <summary>
        /// Verify the public constants and properties of the Convolution Box Format.
        /// </summary>
        static void PublicConstantsManaged() {
            Assert.AreEqual(0x4D464243, ConvolutionBoxFormatConfigurationFile.syncWord);
            Assert.AreEqual("cbf", ConvolutionBoxFormatConfigurationFile.Extension);
            ConvolutionBoxFormatConfigurationFile file = new ConvolutionBoxFormatConfigurationFile("Test", 48000, 1);
            Assert.AreEqual(ConvolutionBoxFormatConfigurationFile.Extension, file.FileExtension);
            Assert.AreEqual(48000, file.SampleRate);
        }

        /// <summary>
        /// Export a configuration file to a Convolution Box Format file on disk and read it back.
        /// </summary>
        static void FilePathRoundTripManaged() {
            int sampleRate = 48000;
            float[] impulse = CreateImpulse(128, .1);
            ConvolutionBoxFormatConfigurationFile file = new ConvolutionBoxFormatConfigurationFile("Test", sampleRate, 1);
            file.InputChannels[0].root.AddBeforeChildren(new Convolver(impulse, sampleRate, 0));
            string path = TempPath();
            try {
                file.Export(path);
                ConvolutionBoxFormatConfigurationFile readBack = new ConvolutionBoxFormatConfigurationFile(path);
                Assert.AreEqual(sampleRate, readBack.SampleRate);
                AssertImpulseClose(impulse, FindConvolver(readBack.SplitPoints[0].Roots[0]).Impulse);
            } finally {
                DeleteIfExists(path);
            }
        }

        /// <summary>
        /// Read a file whose first bytes are not the Convolution Box Format sync word and expect a <see cref="SyncException"/>.
        /// </summary>
        static void InvalidFilePathThrowsManaged() {
            string path = TempPath();
            try {
                File.WriteAllBytes(path, [1, 2, 3, 4, 5, 6, 7, 8]);
                Assert.ThrowsException<SyncException>(() => new ConvolutionBoxFormatConfigurationFile(path));
            } finally {
                DeleteIfExists(path);
            }
        }

        /// <summary>
        /// Verify the public methods inherited from the base configuration file.
        /// </summary>
        static void InheritedApiManaged() {
            ConvolutionBoxFormatConfigurationFile file = new ConvolutionBoxFormatConfigurationFile("Test", 48000, 2);
            // GetChannelIndex: the InputChannel of each channel should map back to its index
            for (int i = 0; i < file.InputChannels.Length; i++) {
                InputChannel input = (InputChannel)file.InputChannels[i].root.Filter;
                Assert.AreEqual(i, file.GetChannelIndex(input));
            }
            // GetSplitPointRoot by channel index and by ReferenceChannel
            Assert.AreEqual(file.InputChannels[0].root, file.GetSplitPointRoot(0, 0));
            Assert.AreEqual(file.InputChannels[1].root, file.GetSplitPointRoot(0, 1));
            InputChannel first = (InputChannel)file.InputChannels[0].root.Filter;
            Assert.AreEqual(file.InputChannels[0].root, file.GetSplitPointRoot(0, first.Channel));
            // RenameSplitPoint
            file.RenameSplitPoint(0, "Renamed");
            Assert.AreEqual("Renamed", file.SplitPoints[0].Name);
        }

        /// <summary>
        /// Export a configuration file to Convolution Box Format into a <see cref="MemoryStream"/> and read it back.
        /// </summary>
        static ConvolutionBoxFormatConfigurationFile RoundTrip(ConvolutionBoxFormatConfigurationFile file) {
            using MemoryStream stream = new MemoryStream();
            file.Export(stream);
            stream.Position = 0;
            return new ConvolutionBoxFormatConfigurationFile(stream, "Test");
        }

        /// <summary>
        /// Create a deterministic test impulse response with a Dirac at the start and a decaying oscillation after it.
        /// </summary>
        /// <param name="length">Number of samples. A power of two keeps the FFT round trip length-stable.</param>
        /// <param name="frequency">Oscillation factor controlling the sample to sample variation.</param>
        static float[] CreateImpulse(int length, double frequency) {
            float[] impulse = new float[length];
            impulse[0] = 1;
            for (int i = 1; i < length; i++) {
                impulse[i] = (float)Math.Sin(i * frequency) / (i + 1);
            }
            return impulse;
        }

        /// <summary>
        /// Assert that an impulse response retrieved from a <see cref="FastConvolver"/> matches the original within the
        /// FFT round trip margin of error.
        /// </summary>
        static void AssertImpulseClose(float[] expected, float[] actual) {
            Assert.AreEqual(expected.Length, actual.Length);
            TestUtils.AssertArrayEquals(expected, actual, impulseDelta);
        }

        /// <summary>
        /// Find the single <see cref="FastConvolver"/> in the subgraph rooted at a node.
        /// </summary>
        static FastConvolver FindConvolver(IFilterGraphNode root) => new IFilterGraphNode[] { root }.MapGraph().Select(x => x.Filter).OfType<FastConvolver>().Single();

        /// <summary>
        /// Get a unique temporary file path for a Convolution Box Format test.
        /// </summary>
        static string TempPath() => Path.Combine(Path.GetTempPath(), "CavernCbfTest_" + Guid.NewGuid().ToString("N") + "." + ConvolutionBoxFormatConfigurationFile.Extension);

        /// <summary>
        /// Delete a test file if it exists.
        /// </summary>
        static void DeleteIfExists(string path) {
            if (File.Exists(path)) {
                File.Delete(path);
            }
        }


        /// <summary>
        /// Tests if a configuration file with a convolution filter can be exported to and read back from Convolution Box Format.
        /// </summary>
        [TestMethod, Timeout(10000)]
        public void ConvolutionRoundTrip() => CavernAmpTest.Run(ConvolutionRoundTripManaged);

        /// <summary>
        /// Tests if convolution filters on several channels can be exported to and read back from Convolution Box Format.
        /// </summary>
        [TestMethod, Timeout(10000)]
        public void MultiChannelConvolutionRoundTrip() => CavernAmpTest.Run(MultiChannelConvolutionRoundTripManaged);

        /// <summary>
        /// Tests if a channel mix (a matrix entry) can be exported to and read back from Convolution Box Format.
        /// </summary>
        [TestMethod, Timeout(10000)]
        public void MatrixMixRoundTrip() => CavernAmpTest.Run(MatrixMixRoundTripManaged);

        /// <summary>
        /// Tests if the sample rate can be exported to and read back from Convolution Box Format.
        /// </summary>
        [TestMethod, Timeout(10000)]
        public void SampleRateRoundTrip() => CavernAmpTest.Run(SampleRateRoundTripManaged);

        /// <summary>
        /// Tests if a matrix mix and a convolution filter together can be exported to and read back from Convolution Box Format.
        /// </summary>
        [TestMethod, Timeout(10000)]
        public void MatrixAndConvolutionCombined() => CavernAmpTest.Run(MatrixAndConvolutionCombinedManaged);

        /// <summary>
        /// Tests if reading a stream whose sync word does not match throws a <see cref="SyncException"/>.
        /// </summary>
        [TestMethod, Timeout(10000)]
        public void InvalidSyncWordThrows() => CavernAmpTest.Run(InvalidSyncWordThrowsManaged);

        /// <summary>
        /// Tests if exporting a configuration that contains a non-convolution filter throws an <see cref="UnsupportedFilterException"/>.
        /// </summary>
        [TestMethod, Timeout(10000)]
        public void UnsupportedFilterThrows() => CavernAmpTest.Run(UnsupportedFilterThrowsManaged);

        /// <summary>
        /// Tests if a configuration file can be created from a custom <see cref="ReferenceChannel"/> layout.
        /// </summary>
        [TestMethod, Timeout(10000)]
        public void LayoutConstructor() => CavernAmpTest.Run(LayoutConstructorManaged);

        /// <summary>
        /// Tests if a configuration file can be converted to Convolution Box Format from another configuration file.
        /// </summary>
        [TestMethod, Timeout(10000)]
        public void ConversionRoundTrip() => CavernAmpTest.Run(ConversionRoundTripManaged);

        /// <summary>
        /// Tests if the public constants and properties of the Convolution Box Format have the expected values.
        /// </summary>
        [TestMethod, Timeout(10000)]
        public void PublicConstants() => CavernAmpTest.Run(PublicConstantsManaged);

        /// <summary>
        /// Tests if a configuration file can be exported to and read back from a Convolution Box Format file on disk.
        /// </summary>
        [TestMethod, Timeout(10000)]
        public void FilePathRoundTrip() => CavernAmpTest.Run(FilePathRoundTripManaged);

        /// <summary>
        /// Tests if reading a file whose sync word does not match throws a <see cref="SyncException"/>.
        /// </summary>
        [TestMethod, Timeout(10000)]
        public void InvalidFilePathThrows() => CavernAmpTest.Run(InvalidFilePathThrowsManaged);

        /// <summary>
        /// Tests if the public methods inherited from the base configuration file work correctly.
        /// </summary>
        [TestMethod, Timeout(10000)]
        public void InheritedApi() => CavernAmpTest.Run(InheritedApiManaged);

        /// <summary>
        /// Allowed margin of error when comparing an impulse response that survived an FFT-based round trip.
        /// </summary>
        const float impulseDelta = .001f;
    }
}
