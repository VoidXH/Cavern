using Cavern.Format.Common;

namespace Cavernize.Logic.Models;

/// <summary>
/// An export format with a fixed FFmpeg encoder name.
/// </summary>
public sealed class SimpleExportFormat(Codec codec, string ffName, int maxChannels, string description) : ExportFormat(codec, maxChannels, description) {
    /// <inheritdoc/>
    public override string FFName => ffName;
}
