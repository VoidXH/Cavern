using Cavern.QuickEQ.Graphing.Overlays.Utilities;
using Cavern.Utilities;

namespace Cavern.QuickEQ.Graphing.Overlays.Markers {
    /// <summary>
    /// A named marker that a graph overlay draws as a vertical line at a position given as a percentage of the graph's width.
    /// </summary>
    public class GridPercentMarker : GridMarker {
        /// <summary>
        /// The position, as a percentage of the graph's width (0 = left edge, 100 = right edge), at which the marker's vertical line is drawn.
        /// </summary>
        public float Position { get; set; }

        /// <summary>
        /// Creates a percentage-position marker with the given name, position, color, and width.
        /// </summary>
        /// <param name="name">The marker's display name.</param>
        /// <param name="position">The position, as a percentage of the graph's width, at which the marker's vertical line is drawn.</param>
        /// <param name="color">RGBA color of the marker's vertical line.</param>
        /// <param name="width">Stroke width in pixels of the marker's vertical line.</param>
        public GridPercentMarker(string name, float position, uint color, int width) : base(name, color, width) => Position = position;

        /// <inheritdoc/>
        public override void DrawOn(DrawableMeasurement target) {
            int center = QMath.RoundToInt(target.Width * Position / 100);
            if (center < 0 || center >= target.Width) {
                return;
            }
            OverlayDrawing.DrawColumn(target, center, Width, Color);
        }
    }
}
