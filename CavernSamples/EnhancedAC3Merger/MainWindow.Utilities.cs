using System.Windows;

using Cavern.Format;
using Cavern.Utilities;

namespace EnhancedAC3Merger;

// Utility functions for the main functionality that are unlikely to be modified
partial class MainWindow {
    /// <summary>
    /// Display an error message popup.
    /// </summary>
    public static void Error(string message) => MessageBox.Show(message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);

    /// <summary>
    /// Get the channels that are part of the bed (2.0, 4.0, 5.0, or 5.1) or null if the bed layout is invalid.
    /// </summary>
    InputChannel[] GetBed() {
        if (fl.Active && fr.Active) {
            if (sl.Active && sr.Active) {
                if (fc.Active) {
                    if (lfe.Active) {
                        return [fl, fr, fc, lfe, sl, sr];
                    } else {
                        return [fl, fr, fc, sl, sr];
                    }
                } else if (!lfe.Active) {
                    return [fl, fr, sl, sr];
                }
            } else if (!fc.Active && !lfe.Active && !sl.Active && !sr.Active) {
                return [fl, fr];
            }
        }
        return null;
    }

    /// <summary>
    /// All override channels must come in pairs. This function checks if they do.
    /// </summary>
    bool CheckPairing() {
        for (int i = 6 /* after bed */; i < inputs.Length; i += 2) {
            if (inputs[i].Active != inputs[i + 1].Active) {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Get the parts that have to be separated. Backwards-compatibility have to be provided, so override streams will
    /// work according to the summary of <see cref="downmixPairs"/>.
    /// </summary>
    InputChannel[][] GetStreams() {
        if (!CheckPairing()) {
            Error("All channels must have their pairs also assigned.");
            return null;
        }

        InputChannel[] bedChannels = GetBed();
        if (bedChannels == null) {
            Error("Invalid bed layout. Only 2.0, 4.0, 5.0, and 5.1 are allowed.");
            return null;
        }

        List<InputChannel[]> result = [bedChannels];
        for (int i = 0; i < downmixPairs.Length; i += 2) {
            if (downmixPairs[i].newChannel.Active) {
                if (!downmixPairs[i].overriddenChannel.Active) {
                    Error("Override streams couldn't be assigned because one of the non-bed channels " +
                        "should override the sides which are unavailable.");
                    return null;
                }

                result.Add([downmixPairs[i].overriddenChannel, downmixPairs[i + 1].overriddenChannel,
                    downmixPairs[i].newChannel, downmixPairs[i + 1].newChannel]);
            }
        }
        return [.. result];
    }

    /// <summary>
    /// Get files that have at least one of their tracks set as an input.
    /// </summary>
    AudioReader[] GetFiles() => inputs.Where(x => x.Active).Select(x => x.SelectedFile).Distinct().SelectArray(x => AudioReader.Open(x));

    /// <summary>
    /// For each of the <see cref="inputs"/>, get which index of the <paramref name="files"/> has the handle for that input.
    /// </summary>
    /// <param name="files">Result of <see cref="GetFiles"/></param>
    /// <remarks>For unsed inputs, the index is -1.</remarks>
    Dictionary<InputChannel, int> Associate(AudioReader[] files) {
        Dictionary<InputChannel, int> result = [];
        for (int i = 0; i < inputs.Length; i++) {
            if (inputs[i].Active) {
                for (int j = 0; j < files.Length; j++) {
                    if (inputs[i].SelectedFile.Equals(files[j].Path)) {
                        result[inputs[i]] = j;
                    }
                }
            } else {
                result[inputs[i]] = -1;
            }
        }
        return result;
    }
}
