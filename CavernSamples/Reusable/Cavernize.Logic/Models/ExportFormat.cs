using Cavern.Format.Common;

using Cavernize.Logic.CavernSettings;
using Cavernize.Logic.Language;

namespace Cavernize.Logic.Models;

/// <summary>
/// A supported export format with mapping to FFmpeg.
/// </summary>
public abstract class ExportFormat(Codec codec, int maxChannels, string description) {
    /// <summary>
    /// Cavern-compatible marking of the format.
    /// </summary>
    public Codec Codec { get; } = codec;

    /// <summary>
    /// Name of the format in FFmpeg.
    /// </summary>
    public abstract string FFName { get; }

    /// <summary>
    /// Maximum channel count of the format, either limited by the format itself or any first or third party integration.
    /// </summary>
    public int MaxChannels { get; } = maxChannels;

    /// <summary>
    /// Information about the format (full name, quality, size).
    /// </summary>
    public string Description { get; } = description;

    /// <summary>
    /// Displays the format's information for ComboBoxes.
    /// </summary>
    public override string ToString() => Description;

    /// <summary>
    /// Get all supported export formats in the user's <paramref name="language"/>.
    /// </summary>
    public static ExportFormat[] GetFormats(RenderingSettings settings) {
        IReadOnlyDictionary<Codec, string> strings = TrackStrings.Active.ExportFormats;
        return [
            new SimpleExportFormat(Codec.AC3, "ac3", 6, strings[Codec.AC3]),
            new SimpleExportFormat(Codec.EnhancedAC3, "eac3", 8, strings[Codec.EnhancedAC3]),
            new SimpleExportFormat(Codec.Opus, "libopus", 64, strings[Codec.Opus]),
            new SimpleExportFormat(Codec.FLAC, "flac", 8, strings[Codec.FLAC]),
            new PCMIntegerExportFormat(settings, strings[Codec.PCM_LE]),
            new SimpleExportFormat(Codec.PCM_Float, "pcm_f32le", 64, strings[Codec.PCM_Float]),
            new SimpleExportFormat(Codec.ADM_BWF, string.Empty, 128, strings[Codec.ADM_BWF]),
            new SimpleExportFormat(Codec.ADM_BWF_Atmos, string.Empty, 128, strings[Codec.ADM_BWF_Atmos]),
            new SimpleExportFormat(Codec.DAMF, string.Empty, 128, strings[Codec.DAMF]),
            new SimpleExportFormat(Codec.LimitlessAudio, string.Empty, int.MaxValue, strings[Codec.LimitlessAudio]),
        ];
    }
}
