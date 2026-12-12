using Cavern.QuickEQ.Graphing;
using Cavern.QuickEQ.Graphing.Overlays;

namespace Test.Cavern.QuickEQ.Graphing;

/// <summary>
/// Tests the <see cref="GraphRenderer"/> class.
/// </summary>
[TestClass]
public class GraphRenderer_Tests {
    /// <summary>
    /// Tests if an empty <see cref="GraphRenderer"/> with a <see cref="LogScaleGrid"/> overlay
    /// still has its gridlines drawn to the pixels, as the base graph controls now do.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void EmptyLogScaleGrid_Drawn() {
        GraphRenderer renderer = new(100, 100);
        renderer.Overlay = new LogScaleGrid(2, 1, 0xFF000000, 9);
        renderer.Clear();

        int width = renderer.Width;
        uint[] pixels = renderer.Pixels;

        // Frame corner
        Assert.AreEqual(0xFF000000u, pixels[0], "Frame corner should be drawn.");
        // Frame top edge
        Assert.AreEqual(0xFF000000u, pixels[0 * width + 50], "Frame top edge should be drawn.");
        // Frame left edge
        Assert.AreEqual(0xFF000000u, pixels[50 * width + 0], "Frame left edge should be drawn.");
        // Inner horizontal grid row (y=50)
        Assert.AreEqual(0xFF000000u, pixels[50 * width + 50], "Inner grid row should be drawn.");

        int nonZero = 0;
        for (int i = 0; i < pixels.Length; i++) {
            if (pixels[i] != 0u) {
                nonZero++;
            }
        }
        Assert.IsTrue(nonZero > 1000, "The full log grid should be drawn, but only " + nonZero + " pixels are non-zero.");
    }

    /// <summary>
    /// Tests that a <see cref="GraphRenderer"/> with no overlay renders to empty pixels.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void EmptyNoOverlay_Empty() {
        GraphRenderer renderer = new(100, 100);
        renderer.Clear();

        for (int i = 0; i < renderer.Pixels.Length; i++) {
            Assert.AreEqual(0u, renderer.Pixels[i], "All pixels should be empty with no overlay.");
        }
    }
}
