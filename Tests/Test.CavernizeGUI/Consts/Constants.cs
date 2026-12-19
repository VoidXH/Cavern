namespace Test.CavernizeGUI;

/// <summary>
/// Constant test values.
/// </summary>
static class Constants {
    /// <summary>
    /// Path of files needed for testing.
    /// </summary>
    internal static readonly string testData = Path.Combine(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..")), "TestData");

    /// <summary>
    /// A file containing a video, an unknown audio, an audio with signal, and a silent audio.
    /// </summary>
    internal static readonly string multitrackTestFile = Path.Combine(testData, "Containers", "Matroska", "Multitrack.mkv");
}
