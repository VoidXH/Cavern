using Cavern.Channels;
using Cavern.Filters;
using Cavern.Filters.Utilities;
using Cavern.Format.ConfigurationFile;
using Cavern.Format.ConfigurationFile.Presets;
using Cavern.QuickEQ.Crossover;
using Cavern.QuickEQ.Crossover.Enums;
using Cavern.Utilities;

using Test.Cavern.QuickEQ.Consts;
using Test.Cavern.QuickEQ.Format.Consts;
using Test.Cavern.QuickEQ.Format.Utilities;

using ConfigFile = Cavern.Format.ConfigurationFile.ConfigurationFile;
using Xover = Cavern.QuickEQ.Crossover.Crossover;

namespace Test.Cavern.QuickEQ.Format.ConfigurationFile.Presets;

/// <summary>
/// Tests the <see cref="CrossoverFilterSet"/> class.
/// </summary>
[TestClass]
public class CrossoverFilterSet_Tests {
    /// <summary>
    /// Returns true if the LFE or non-LFE channels get filtered by a <see cref="WaldoFilter"/>.
    /// </summary>
    static bool HitsWaldo(ConfigFile config, CrossoverDescription crossover, bool checkLFE) {
        (string name, IFilterGraphNode root)[] channels = config.InputChannels;
        for (int i = 0; i < channels.Length; i++) {
            if (crossover.Mixing[i].mixHere == checkLFE) {
                HashSet<IFilterGraphNode> map = FilterGraphNodeUtils.MapGraph([channels[i].root]);
                if (map.Any(x => x.Filter is WaldoFilter)) {
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>
    /// Preparation for adding filters using the standard API of <see cref="CrossoverFilterSet"/>, like <see cref="CrossoverFilterSet.OnCrossovered"/>.
    /// Creates the <see cref="CrossoverFilterSet"/> where only the filter has to be set.
    /// </summary>
    static CrossoverFilterSet FilterTestPre(Xover crossover) => new(string.Empty, crossover, Constants.sampleRate, Constants.convolutionLength);

    /// <summary>
    /// Test if the given filter is present and present only on the wanted channels.
    /// </summary>
    static void FilterTestPost(CrossoverFilterSet set, Xover crossover, bool onMains, bool onLFE) {
        CrossoverDescription mixing = crossover.Mixing;
        CavernFilterStudioConfigurationFile config = new(string.Empty, mixing.Channels);
        IFilterGraphNode[] outputs = [.. config.InputChannels.Select(x => x.root.Children[0])];
        set.Add(config, 0);

        Assert.AreEqual(onMains, HitsWaldo(config, mixing, false), "Failed on mains.");
        Assert.AreEqual(onLFE, HitsWaldo(config, mixing, true), "Failed on LFE(s).");

        (string name, IFilterGraphNode root)[] inputs = config.InputChannels;
        for (int i = 0; i < inputs.Length; i++) {
            inputs[i].root.AssertReachesOwnOutput();
            outputs[i].AssertReachesOwnInput();
        }
    }

    /// <summary>
    /// Tests if <see cref="CrossoverFilterSet.OnCrossovered"/> works as intended on the selected system.
    /// </summary>
    static void OnCrossovered(Xover crossover) {
        CrossoverFilterSet set = FilterTestPre(crossover);
        set.OnCrossovered = new WaldoFilter();
        FilterTestPost(set, crossover, true, false);
    }

    /// <summary>
    /// Tests if <see cref="CrossoverFilterSet.OnLFEInput"/> works as intended on the selected system.
    /// </summary>
    static void OnLFEInput(Xover crossover) {
        CrossoverFilterSet set = FilterTestPre(crossover);
        set.OnLFEInput = new WaldoFilter();
        FilterTestPost(set, crossover, false, true);
    }

    /// <summary>
    /// Tests if <see cref="CrossoverFilterSet.OnEntireBass"/> works as intended on the selected system.
    /// </summary>
    static void OnEntireBass(Xover crossover) {
        CrossoverFilterSet set = FilterTestPre(crossover);
        set.OnEntireBass = new WaldoFilter();
        FilterTestPost(set, crossover, true, true);
    }

    /// <summary>
    /// Tests if <see cref="CrossoverFilterSet.OnCrossovered"/> works as intended on a multi-subwoofer system (4.2).
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void OnCrossovered4_2() => OnCrossovered(Crossovers.Basic4_2);

    /// <summary>
    /// Tests if <see cref="CrossoverFilterSet.OnLFEInput"/> works as intended on a multi-subwoofer system (4.2).
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void OnLFEInput4_2() => OnLFEInput(Crossovers.Basic4_2);

    /// <summary>
    /// Tests if <see cref="CrossoverFilterSet.OnEntireBass"/> works as intended on a multi-subwoofer system (4.2).
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void OnEntireBass4_2() => OnEntireBass(Crossovers.Basic4_2);

    /// <summary>
    /// Tests if <see cref="CrossoverFilterSet.OnCrossovered"/> works as intended on a single subwoofer system (5.1).
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void OnCrossovered5_1() => OnCrossovered(Crossovers.Basic5_1);

    /// <summary>
    /// Tests if <see cref="CrossoverFilterSet.OnLFEInput"/> works as intended on a single subwoofer system (5.1).
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void OnLFEInput5_1() => OnLFEInput(Crossovers.Basic5_1);

    /// <summary>
    /// Tests if <see cref="CrossoverFilterSet.OnEntireBass"/> works as intended on a single subwoofer system (5.1).
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void OnEntireBass5_1() => OnEntireBass(Crossovers.Basic5_1);

    /// <summary>
    /// Tests if a 4th-order <see cref="CrossoverFilterSet"/> created through the order/slope constructor
    /// produces 2-stage lowpass and highpass cascades in the filter graph.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void Add_4thOrder_Creates2StageCascades() {
        CrossoverDescription mixing = Crossovers.Basic5_1.Mixing;
        CrossoverFilterSet set = new(string.Empty, CrossoverType.Biquad, Constants.sampleRate, Constants.convolutionLength, mixing, 4, CrossoverSlope.Butterworth);
        CavernFilterStudioConfigurationFile config = new(string.Empty, mixing.Channels);
        set.Add(config, 0);

        HashSet<IFilterGraphNode> graph = FilterGraphNodeUtils.MapGraph(config.InputChannels.Select(x => x.root));

        // ComplexFilters are expanded into their individual filters on addition, so no ComplexFilter node remains.
        Assert.IsFalse(graph.Any(x => x.Filter is ComplexFilter), "A ComplexFilter node was left unexpanded in the graph.");

        Lowpass[] lowpasses = graph.Where(x => x.Filter is Lowpass).Select(x => (Lowpass)x.Filter).ToArray();
        Highpass[] highpasses = graph.Where(x => x.Filter is Highpass).Select(x => (Highpass)x.Filter).ToArray();

        Assert.AreEqual(10, lowpasses.Length, "Expected 5 mains × 2 lowpass stages in the graph.");
        Assert.AreEqual(10, highpasses.Length, "Expected 5 mains × 2 highpass stages in the graph.");
    }

    /// <summary>
    /// Tests that non-LFE inputs reach their own and an LFE output.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void NonLFEInputsReachLFEAndOwnOutput() {
        Xover crossover = Crossovers.Basic5_1;
        CrossoverDescription mixing = crossover.Mixing;
        CrossoverFilterSet set = FilterTestPre(crossover);
        CavernFilterStudioConfigurationFile config = new(string.Empty, mixing.Channels);
        set.Add(config, 0);

        HashSet<int> lfeIndices = [.. mixing.GetOutputs()];
        ReferenceChannel[] lfeChannels = mixing.GetOutputs().SelectArray(lfeIndex => ((InputChannel)config.InputChannels[lfeIndex].root.Filter).Channel);

        (string name, IFilterGraphNode root)[] inputs = config.InputChannels;
        for (int i = 0; i < inputs.Length; i++) {
            if (lfeIndices.Contains(i)) {
                continue;
            }

            ReferenceChannel inputChannel = ((InputChannel)inputs[i].root.Filter).Channel;
            HashSet<IFilterGraphNode> map = FilterGraphNodeUtils.MapGraph([inputs[i].root]);

            Assert.IsTrue(map.Any(x => x.Filter is OutputChannel outCh && outCh.Channel == inputChannel), $"{inputChannel} does not reach its own output.");
            Assert.IsTrue(map.Any(x => x.Filter is OutputChannel outCh && Array.IndexOf(lfeChannels, outCh.Channel) >= 0), $"{inputChannel} does not reach the LFE output.");
        }
    }
}
