using Cavern.QuickEQ.Graphing.Overlays.Utilities;
using Cavern.Utilities;

namespace Cavern.QuickEQ.Graphing.Overlays.Markers {
    /// <summary>
    /// A named frequency marker that a graph overlay draws as a vertical line at a given frequency.
    /// </summary>
    public class GridFrequencyMarker : GridMarker {
        /// <summary>
        /// The frequency in Hz at which the marker's vertical line is drawn.
        /// </summary>
        public float Frequency { get; set; }

        /// <summary>
        /// Creates a frequency marker with the given name, frequency, color, and width.
        /// </summary>
        /// <param name="name">The marker's display name.</param>
        /// <param name="frequency">The frequency in Hz at which the marker's vertical line is drawn.</param>
        /// <param name="color">RGBA color of the marker's vertical line.</param>
        /// <param name="width">Stroke width in pixels of the marker's vertical line.</param>
        public GridFrequencyMarker(string name, float frequency, uint color, int width) : base(name, color, width) => Frequency = frequency;

        /// <inheritdoc/>
        public override void DrawOn(DrawableMeasurement target) {
            if (target.StartFrequency > 0 && Frequency > target.StartFrequency && Frequency < target.EndFrequency) {
                int center = QMath.RoundToInt(target.GetWidthAt(Frequency));
                if (center >= 0 && center < target.Width) {
                    OverlayDrawing.DrawColumn(target, center, Width, Color);
                }
            }
        }
    }
}
