using Cavern.QuickEQ.Graphing;
using Cavern.QuickEQ.Utilities;

namespace Test.Cavern.QuickEQ.Graphing;

/// <summary>
/// Tests the <see cref="WaveformRenderer"/> class and the waveform scaling it relies on.
/// </summary>
[TestClass]
public class WaveformRenderer_Tests {
    /// <summary>
    /// Tests that <see cref="GraphUtils.Scale"/> fills every output slot. A post-decrement of the length once left the final slot at zero,
    /// dropping the last slice of the waveform.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void Scale_FillsEverySlot() {
        float[] source = new float[100];
        source[99] = 1f;
        float[] result = GraphUtils.Scale(source, 10);
        Assert.AreEqual(10, result.Length, "The scaled array should have the requested length.");
        Assert.AreEqual(1f, result[9], "The last slot should hold the peak of the last source slice, not zero.");
    }

    /// <summary>
    /// Tests that <see cref="WaveformRenderer.AddWaveform"/> downsamples a long waveform to one band per renderer pixel.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void AddWaveform_WideRenderer_OneBandPerPixel() {
        WaveformRenderer renderer = new(100, 100);
        float[] waveform = new float[3072];
        for (int i = 0; i < waveform.Length; i++) {
            waveform[i] = i % 2 == 0 ? 1f : -1f;
        }
        RenderedCurve curve = renderer.AddWaveform(waveform, 0xFFFFFFFF);
        Assert.AreEqual(100, curve.Curve.Bands.Count, "The waveform should be downsampled to one band per pixel.");
    }

    /// <summary>
    /// Tests that <see cref="WaveformRenderer.AddWaveform"/> keeps every sample when the renderer is too narrow to downsample to,
    /// instead of producing a 0-band or 1-band equalizer. This is the state a waveform graph is in before WPF lays it out.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void AddWaveform_NarrowRenderer_KeepsAllSamples() {
        WaveformRenderer renderer = new(1, 100);
        float[] waveform = new float[3072];
        RenderedCurve curve = renderer.AddWaveform(waveform, 0xFFFFFFFF);
        Assert.AreEqual(3072, curve.Curve.Bands.Count, "The waveform should not be downsampled when the renderer is too narrow.");
    }
}