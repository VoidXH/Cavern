using Cavern.Format.Common;

using Cavernize.Logic.CavernSettings;

namespace Cavernize.Logic.Models;

/// <summary>
/// A PCM export format that selects its encoder based on the rendering settings.
/// </summary>
public sealed class PCMIntegerExportFormat(RenderingSettings settings, string description) : ExportFormat(Codec.PCM_LE, 64, description) {
    /// <inheritdoc/>
    public override string FFName => settings.Force24Bit ? "pcm_s24le" : "pcm_s16le";
}
