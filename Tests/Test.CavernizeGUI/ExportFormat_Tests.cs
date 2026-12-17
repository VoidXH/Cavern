using Cavernize.Logic.CavernSettings;
using Cavernize.Logic.Models;

namespace Test.CavernizeGUI;

/// <summary>
/// Tests FFmpeg encoder selection for export formats.
/// </summary>
[TestClass]
public class ExportFormat_Tests {
    /// <summary>
    /// Tests that forced 24-bit PCM uses FFmpeg's 24-bit PCM encoder.
    /// </summary>
    [TestMethod]
    public void PCM24Bit_Uses24BitFFmpegEncoder() {
        RenderingSettings settings = new();
        PCMIntegerExportFormat format = new(settings, "PCM");

        Assert.AreEqual("pcm_s16le", format.FFName);

        settings.Force24Bit = true;
        Assert.AreEqual("pcm_s24le", format.FFName);

        settings.Force24Bit = false;
        Assert.AreEqual("pcm_s16le", format.FFName);
    }
}
