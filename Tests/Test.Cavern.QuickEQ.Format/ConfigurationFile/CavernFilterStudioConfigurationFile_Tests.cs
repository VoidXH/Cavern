using System.Linq;
using System.Xml;

using Cavern.Channels;
using Cavern.Filters;
using Cavern.Filters.Utilities;
using Cavern.Format.ConfigurationFile;
using Cavern.Format.ConfigurationFile.Presets;
using Cavern.QuickEQ.Crossover;
using Cavern.QuickEQ.Crossover.Enums;

using Test.Cavern.QuickEQ.Consts;
using Test.Cavern.QuickEQ.Format.Consts;

namespace Test.Cavern.QuickEQ.Format.ConfigurationFile;

/// <summary>
/// Tests the <see cref="CavernFilterStudioConfigurationFile"/> class.
/// </summary>
[TestClass]
public class CavernFilterStudioConfigurationFile_Tests {
    /// <summary>
    /// Tests if <see cref="CavernFilterStudioConfigurationFile"/> is initialized with the correct channels for 6 channel mode (5.1).
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void ChannelsAssigned_51() {
        CavernFilterStudioConfigurationFile config = new(string.Empty, 6);
        ReferenceChannel[] reference = ChannelPrototype.ref510;
        (string name, IFilterGraphNode root)[] channels = config.InputChannels;
        for (int i = 0; i < 6; i++) {
            if (channels[i].root.Filter is InputChannel input) {
                Assert.AreEqual(reference[i], input.Channel);
            } else {
                Assert.Fail($"Channel {i} doesn't start with an InputChannel filter.");
            }
        }
    }

    /// <summary>
    /// Tests if a 2nd-order <see cref="CrossoverFilterSet"/> added to a <see cref="CavernFilterStudioConfigurationFile"/>
    /// can be exported to memory without throwing.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void Add_2ndOrderCrossover_ExportsToMemory() {
        CrossoverDescription mixing = Crossovers.Basic5_1.Mixing;
        CavernFilterStudioConfigurationFile configuration = new("Test", mixing.Channels);
        CrossoverFilterSet set = new(string.Empty, CrossoverType.Biquad, Constants.sampleRate, Constants.convolutionLength, mixing, 2, CrossoverSlope.Butterworth);
        set.Add(configuration, 0);
        string xml = configuration.ExportToMemory();

        Assert.IsTrue(xml.Length > 0);
        Assert.IsTrue(xml.Contains(nameof(Lowpass)) || xml.Contains(nameof(Highpass)));
        AssertXmlValid(xml);
    }

    /// <summary>
    /// Tests if a 4th-order <see cref="CrossoverFilterSet"/> expanded into its <see cref="ComplexFilter"/> stages
    /// can be exported to memory without throwing, with each stage as its own filter node.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void Add_4thOrderCrossover_ExportsToMemory() {
        CrossoverDescription mixing = Crossovers.Basic5_1.Mixing;
        CavernFilterStudioConfigurationFile configuration = new("Test", mixing.Channels);
        CrossoverFilterSet set = new(string.Empty, CrossoverType.Biquad, Constants.sampleRate, Constants.convolutionLength, mixing, 4, CrossoverSlope.Butterworth);
        set.Add(configuration, 0);
        string xml = configuration.ExportToMemory();

        Assert.IsTrue(xml.Length > 0);
        // Each biquad stage is exported as a separate filter node, never a ComplexFilter node.
        Assert.IsFalse(xml.Contains(nameof(ComplexFilter)));
        AssertXmlValid(xml);
    }

    static void AssertXmlValid(string xml) {
        XmlDocument document = new XmlDocument();
        document.LoadXml(xml);
        Assert.IsNotNull(document.DocumentElement);
        Assert.AreEqual(nameof(CavernFilterStudioConfigurationFile), document.DocumentElement.Name);
    }
}
