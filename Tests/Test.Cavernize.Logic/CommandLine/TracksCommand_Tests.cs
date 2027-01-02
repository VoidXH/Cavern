using Cavernize.Logic.CommandLine;
using Cavernize.Logic.Language;

using Test.Cavernize.Logic.Utilities;

namespace Test.Cavernize.Logic.CommandLine;

/// <summary>
/// Tests the -tracks command line parameter.
/// </summary>
[TestClass]
public class TracksCommand_Tests {
    /// <summary>
    /// Tests if a non-container standalone audio file also works with the -tracks command
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void SupportedForAudioFile() {
        MockCavernizeApp app = new MockCavernizeApp();
        (string output, string error) = ConsoleUtils.Redirect(() => CommandLineProcessor.Initialize([
            "-i", Constants.emptyWavTestFile, "-trks"
        ], app));

        Assert.AreEqual("[0] " + TrackStrings.Active["PCMLE"] + Environment.NewLine, output, "A single PCM track must be found.");
        Assert.AreEqual(string.Empty, error, "An error has happened: " + error);
    }
}
