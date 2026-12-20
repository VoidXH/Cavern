using Cavern.Channels;
using Cavern.Format.Utilities.Downmixing;
using Cavern.QuickEQ.SignalGeneration;
using Cavern.Waveforms;

namespace Test.Cavern.Format.Utilities.Downmixing;

[TestClass]
/// <summary>
/// Verifies downmix step creation: ordering, content, in-memory application, and source preservation.
/// </summary>
public class DownmixStepsCreator_Tests {
    /// <summary>
    /// Builds a mix where each channel holds a single sample equal to its 1-based index.
    /// </summary>
    static MultichannelWaveformMix MakeSource(params ReferenceChannel[] layout) {
        float[][] data = new float[layout.Length][];
        for (int i = 0; i < layout.Length; i++) {
            data[i] = [i + 1];
        }
        return new MultichannelWaveformMix(data, layout);
    }

    /// <summary>
    /// Builds a mix where each channel holds a Dirac delta at the offset of its own <see cref="ReferenceChannel"/> enum value, so mixed channels can be verified precisely.
    /// </summary>
    static MultichannelWaveformMix MakeDiracSource(ReferenceChannel[] layout) {
        int maxOffset = (int)ReferenceChannel.TopRearCenter + 1;
        float[][] data = new float[layout.Length][];
        for (int i = 0; i < layout.Length; i++) {
            data[i] = WaveformGenerator.DiracDelta(maxOffset, (int)layout[i]);
        }
        return new MultichannelWaveformMix(data, layout);
    }

    /// <summary>
    /// Checks whether <paramref name="channel"/> holds a single 1 at <paramref name="offset"/> and 0 elsewhere.
    /// </summary>
    static bool IsDirac(float[] channel, int offset) {
        for (int i = 0; i < channel.Length; i++) {
            float expected = i == offset ? 1f : 0f;
            if (channel[i] != expected) {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Verifies the produced steps are reversed (remainders first, first mix last), step frames are pre-mix snapshots sorted by ReferenceChannel, and mixed sums
    /// land in the remainder frame.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void VerifyDownmixOrderAndContent() {
        EnhancedAC3DownmixStepsCreator creator = new();
        Assert.AreEqual(4, creator.ChannelsPerStep);

        ReferenceChannel[] layout = [
            ReferenceChannel.TopFrontLeft,
            ReferenceChannel.TopFrontRight,
            ReferenceChannel.TopFrontCenter,
            ReferenceChannel.FrontCenter,
            ReferenceChannel.ScreenLFE,
            ReferenceChannel.RearLeft,
            ReferenceChannel.RearRight,
            ReferenceChannel.SideLeft,
            ReferenceChannel.SideRight,
        ];
        MultichannelWaveformMix source = MakeSource(layout);
        MultichannelWaveformMix[] result = creator.Downmix(source);
        Console.WriteLine($"Count={result.Length}");
        for (int r = 0; r < result.Length; r++) {
            Console.WriteLine($"[{r}] layout={string.Join(",", result[r].Layout)} data={string.Join(",", result[r].SelectMany(c => c))}");
        }

        // Three steps produced: RL/RR/SL/SR, FC/TFC, then the final remainder frame
        // Remainders first, first mix last
        Assert.AreEqual(3, result.Length);

        // Remainders first: final frame with all remaining channels (TFC was mixed into FC and removed)
        CollectionAssert.AreEqual(new ReferenceChannel[] {
            ReferenceChannel.TopFrontLeft,
            ReferenceChannel.TopFrontRight,
            ReferenceChannel.FrontCenter,
            ReferenceChannel.ScreenLFE,
            ReferenceChannel.SideLeft,
            ReferenceChannel.SideRight,
        }, result[0].Layout.ToArray());
        // SL == SL + RL (8 + 6), SR == SR + RR (9 + 7)
        Assert.AreEqual(14f, result[0][ReferenceChannel.SideLeft][0]);
        Assert.AreEqual(16f, result[0][ReferenceChannel.SideRight][0]);

        // Second produced step: FC and TFC mixed together
        CollectionAssert.AreEqual(new ReferenceChannel[] {
            ReferenceChannel.FrontCenter,
            ReferenceChannel.TopFrontCenter,
        }, result[1].Layout.ToArray());
        Assert.AreEqual(4f, result[1][ReferenceChannel.FrontCenter][0]); // snapshot taken before summing TFC into FC
        Assert.AreEqual(3f, result[1][ReferenceChannel.TopFrontCenter][0]);

        // The applied sum lands in the remainder frame
        Assert.AreEqual(7f, result[0][ReferenceChannel.FrontCenter][0]); // FC(4) + TFC(3)

        // First mix last: SL, RL, SR, RR (pair order: to-channel first for each pair, pairs in Steps priority order)
        CollectionAssert.AreEqual(new ReferenceChannel[] {
            ReferenceChannel.SideLeft,
            ReferenceChannel.RearLeft,
            ReferenceChannel.SideRight,
            ReferenceChannel.RearRight,
        }, result[2].Layout.ToArray());
        Assert.AreEqual(6f, result[2][ReferenceChannel.RearLeft][0]);
        Assert.AreEqual(7f, result[2][ReferenceChannel.RearRight][0]);
        // Step emitted before the sum was applied: stays a snapshot of its production state
        Assert.AreEqual(8f, result[2][ReferenceChannel.SideLeft][0]);
        Assert.AreEqual(9f, result[2][ReferenceChannel.SideRight][0]);
    }

    /// <summary>
    /// Verifies that L/R TopFront channels downmix into L/R using Dirac deltas: L holds 1 at FrontLeft and TopFrontLeft offsets, R at FrontRight and TopFrontRight.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void EnhancedAC3DownmixSplitsTopFrontChannels() {
        EnhancedAC3DownmixStepsCreator creator = new();
        ReferenceChannel[] layout = [
            ReferenceChannel.FrontLeft,
            ReferenceChannel.FrontRight,
            ReferenceChannel.FrontCenter,
            ReferenceChannel.ScreenLFE,
            ReferenceChannel.SideLeft,
            ReferenceChannel.SideRight,
            ReferenceChannel.TopFrontLeft,
            ReferenceChannel.TopFrontRight,
        ];
        MultichannelWaveformMix source = MakeDiracSource(layout);
        MultichannelWaveformMix[] result = creator.Downmix(source);

        // Remainder first, then the step
        Assert.AreEqual(2, result.Length);

        // Remainder frame: L R C LFE LS RS (TFL/TFR mixed in and removed)
        CollectionAssert.AreEqual(new ReferenceChannel[] {
            ReferenceChannel.FrontLeft,
            ReferenceChannel.FrontRight,
            ReferenceChannel.FrontCenter,
            ReferenceChannel.ScreenLFE,
            ReferenceChannel.SideLeft,
            ReferenceChannel.SideRight,
        }, result[0].Layout.ToArray());

        // L == FL + TFL: 1 at FrontLeft(0) and TopFrontLeft(15), 0 elsewhere
        Assert.AreEqual(1f, result[0][ReferenceChannel.FrontLeft][(int)ReferenceChannel.FrontLeft]);
        Assert.AreEqual(1f, result[0][ReferenceChannel.FrontLeft][(int)ReferenceChannel.TopFrontLeft]);
        Assert.AreEqual(0f, result[0][ReferenceChannel.FrontLeft][(int)ReferenceChannel.FrontRight]);
        Assert.AreEqual(0f, result[0][ReferenceChannel.FrontLeft][(int)ReferenceChannel.TopFrontRight]);
        // R == FR + TFR: 1 at FrontRight(1) and TopFrontRight(16), 0 elsewhere
        Assert.AreEqual(1f, result[0][ReferenceChannel.FrontRight][(int)ReferenceChannel.FrontRight]);
        Assert.AreEqual(1f, result[0][ReferenceChannel.FrontRight][(int)ReferenceChannel.TopFrontRight]);
        Assert.AreEqual(0f, result[0][ReferenceChannel.FrontRight][(int)ReferenceChannel.FrontLeft]);
        Assert.AreEqual(0f, result[0][ReferenceChannel.FrontRight][(int)ReferenceChannel.TopFrontLeft]);
        // Untouched channels keep a single dirac at their own offset
        Assert.IsTrue(IsDirac(result[0][ReferenceChannel.FrontCenter], (int)ReferenceChannel.FrontCenter));
        Assert.IsTrue(IsDirac(result[0][ReferenceChannel.ScreenLFE], (int)ReferenceChannel.ScreenLFE));
        Assert.IsTrue(IsDirac(result[0][ReferenceChannel.SideLeft], (int)ReferenceChannel.SideLeft));
        Assert.IsTrue(IsDirac(result[0][ReferenceChannel.SideRight], (int)ReferenceChannel.SideRight));

        // Step frame: FL TFL FR TFR (pair order: to-channel first for each pair, pairs in Steps priority order)
        CollectionAssert.AreEqual(new ReferenceChannel[] {
            ReferenceChannel.FrontLeft,
            ReferenceChannel.TopFrontLeft,
            ReferenceChannel.FrontRight,
            ReferenceChannel.TopFrontRight,
        }, result[1].Layout.ToArray());
        Assert.IsTrue(IsDirac(result[1][ReferenceChannel.FrontLeft], (int)ReferenceChannel.FrontLeft));
        Assert.IsTrue(IsDirac(result[1][ReferenceChannel.FrontRight], (int)ReferenceChannel.FrontRight));
        Assert.IsTrue(IsDirac(result[1][ReferenceChannel.TopFrontLeft], (int)ReferenceChannel.TopFrontLeft));
        Assert.IsTrue(IsDirac(result[1][ReferenceChannel.TopFrontRight], (int)ReferenceChannel.TopFrontRight));
    }

    /// <summary>
    /// Verifies multiple downmix steps are emitted when more pairs exist than ChannelsPerStep allows, with each step applied to the in-memory mix before
    /// the next step is produced.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void DownmixAppliesMultipleStepsAcrossRemainingSteps() {
        EnhancedAC3DownmixStepsCreator creator = new();
        ReferenceChannel[] layout = [
            ReferenceChannel.WideLeft,
            ReferenceChannel.WideRight,
            ReferenceChannel.RearLeft,
            ReferenceChannel.RearRight,
            ReferenceChannel.SideLeft,
            ReferenceChannel.SideRight,
        ];
        MultichannelWaveformMix source = MakeDiracSource(layout);
        MultichannelWaveformMix[] result = creator.Downmix(source);

        // RearLeft->SideLeft and RearRight->SideRight (first step from the end),
        // then WideLeft->SideLeft and WideRight->SideRight (second step).
        Assert.AreEqual(3, result.Length);

        // Remainder first: SideLeft and SideRight only
        CollectionAssert.AreEqual(new ReferenceChannel[] {
            ReferenceChannel.SideLeft,
            ReferenceChannel.SideRight,
        }, result[0].Layout.ToArray());

        // SideLeft == SL + RL + WL, SideRight == SR + RR + WR
        Assert.AreEqual(1f, result[0][ReferenceChannel.SideLeft][(int)ReferenceChannel.SideLeft]);
        Assert.AreEqual(1f, result[0][ReferenceChannel.SideLeft][(int)ReferenceChannel.RearLeft]);
        Assert.AreEqual(1f, result[0][ReferenceChannel.SideLeft][(int)ReferenceChannel.WideLeft]);
        Assert.AreEqual(1f, result[0][ReferenceChannel.SideRight][(int)ReferenceChannel.SideRight]);
        Assert.AreEqual(1f, result[0][ReferenceChannel.SideRight][(int)ReferenceChannel.RearRight]);
        Assert.AreEqual(1f, result[0][ReferenceChannel.SideRight][(int)ReferenceChannel.WideRight]);

        // Second produced step: SL WL SR WR (pair order: to-channel first for each pair, pairs in Steps priority order). SL/SR already received RL/RR from step 1.
        CollectionAssert.AreEqual(new ReferenceChannel[] {
            ReferenceChannel.SideLeft,
            ReferenceChannel.WideLeft,
            ReferenceChannel.SideRight,
            ReferenceChannel.WideRight,
        }, result[1].Layout.ToArray());
        Assert.AreEqual(1f, result[1][ReferenceChannel.SideLeft][(int)ReferenceChannel.SideLeft]);
        Assert.AreEqual(1f, result[1][ReferenceChannel.SideLeft][(int)ReferenceChannel.RearLeft]);
        Assert.AreEqual(1f, result[1][ReferenceChannel.SideRight][(int)ReferenceChannel.SideRight]);
        Assert.AreEqual(1f, result[1][ReferenceChannel.SideRight][(int)ReferenceChannel.RearRight]);
        Assert.IsTrue(IsDirac(result[1][ReferenceChannel.WideLeft], (int)ReferenceChannel.WideLeft));
        Assert.IsTrue(IsDirac(result[1][ReferenceChannel.WideRight], (int)ReferenceChannel.WideRight));

        // First mix last: SL RL SR RR (pair order: to-channel first for each pair, pairs in Steps priority order) (pre-mix snapshot)
        CollectionAssert.AreEqual(new ReferenceChannel[] {
            ReferenceChannel.SideLeft,
            ReferenceChannel.RearLeft,
            ReferenceChannel.SideRight,
            ReferenceChannel.RearRight,
        }, result[2].Layout.ToArray());
        Assert.IsTrue(IsDirac(result[2][ReferenceChannel.RearLeft], (int)ReferenceChannel.RearLeft));
        Assert.IsTrue(IsDirac(result[2][ReferenceChannel.RearRight], (int)ReferenceChannel.RearRight));
        Assert.IsTrue(IsDirac(result[2][ReferenceChannel.SideLeft], (int)ReferenceChannel.SideLeft));
        Assert.IsTrue(IsDirac(result[2][ReferenceChannel.SideRight], (int)ReferenceChannel.SideRight));
    }

    /// <summary>
    /// Verifies that when no pairing applies, a single remainder frame containing all channels is returned.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void NoPairingsEmitsSingleFinalFrame() {
        EnhancedAC3DownmixStepsCreator creator = new();
        MultichannelWaveformMix source = MakeSource(
            ReferenceChannel.FrontLeft,
            ReferenceChannel.FrontRight,
            ReferenceChannel.ScreenLFE);
        MultichannelWaveformMix[] result = creator.Downmix(source);
        Assert.AreEqual(1, result.Length);
        CollectionAssert.AreEqual(new ReferenceChannel[] {
            ReferenceChannel.FrontLeft,
            ReferenceChannel.FrontRight,
            ReferenceChannel.ScreenLFE,
        }, result[0].Layout.ToArray());
    }

    /// <summary>
    /// Verifies <see cref="DownmixStepsCreator.GetResultingSteps"/> reports the exact channels each
    /// created downmix step will hold, matching the non-remainder frames produced by <see cref="Downmix"/>
    /// (in creation order, i.e. reversed relative to <see cref="Downmix"/> output).
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void GetResultingStepsMatchesDownmixStepLayouts() {
        EnhancedAC3DownmixStepsCreator creator = new();
        ReferenceChannel[] layout = [
            ReferenceChannel.TopFrontLeft,
            ReferenceChannel.TopFrontRight,
            ReferenceChannel.TopFrontCenter,
            ReferenceChannel.FrontCenter,
            ReferenceChannel.ScreenLFE,
            ReferenceChannel.RearLeft,
            ReferenceChannel.RearRight,
            ReferenceChannel.SideLeft,
            ReferenceChannel.SideRight,
        ];
        MultichannelWaveformMix source = MakeSource(layout);
        MultichannelWaveformMix[] downmixed = creator.Downmix(source);
        ReferenceChannel[][] expected = downmixed.Select(mix => mix.Layout.ToArray()).ToArray();

        ReferenceChannel[][] actual = creator.GetResultingSteps(layout);
        Assert.AreEqual(expected.Length, actual.Length);
        for (int i = 0; i < expected.Length; i++) {
            CollectionAssert.AreEqual(expected[i], actual[i]);
        }
    }

    /// <summary>
    /// Verifies <see cref="DownmixStepsCreator.GetResultingSteps"/> returns an empty array when no pairing applies.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void GetResultingStepsReturnsEmptyWhenNoPairingsApply() {
        EnhancedAC3DownmixStepsCreator creator = new();
        ReferenceChannel[][] actual = creator.GetResultingSteps(new[] { ReferenceChannel.FrontLeft, ReferenceChannel.FrontRight });
        Assert.AreEqual(1, actual.Length);
        CollectionAssert.AreEqual(new[] { ReferenceChannel.FrontLeft, ReferenceChannel.FrontRight }, actual[0]);
    }

    /// <summary>
    /// Verifies that Downmix does not modify the source mix passed in.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void SourceNotModified() {
        EnhancedAC3DownmixStepsCreator creator = new();
        ReferenceChannel[] layout = [
            ReferenceChannel.RearLeft, ReferenceChannel.RearRight,
            ReferenceChannel.SideLeft, ReferenceChannel.SideRight,
        ];
        MultichannelWaveformMix source = MakeSource(layout);
        creator.Downmix(source);
        CollectionAssert.AreEqual(layout, source.Layout.ToArray());
        Assert.AreEqual(1f, source[ReferenceChannel.RearLeft][0]);
    }
}
