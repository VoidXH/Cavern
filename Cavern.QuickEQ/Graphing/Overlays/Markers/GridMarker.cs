namespace Cavern.QuickEQ.Graphing.Overlays.Markers {
    /// <summary>
    /// A named marker that a graph overlay draws as a vertical line, carrying the name, color, and stroke width shared by all marker types.
    /// </summary>
    public abstract class GridMarker {
        /// <summary>
        /// The marker's display name.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// RGBA color of the marker's vertical line.
        /// </summary>
        public uint Color { get; set; }

        /// <summary>
        /// Stroke width in pixels of the marker's vertical line.
        /// </summary>
        public int Width { get; set; }

        /// <summary>
        /// Draws this marker's vertical line onto the <paramref name="target"/>.
        /// </summary>
        /// <param name="target">The graph image the marker's vertical line is drawn onto.</param>
        public abstract void DrawOn(DrawableMeasurement target);

        /// <summary>
        /// Creates a marker with the given name, color, and stroke width.
        /// </summary>
        /// <param name="name">The marker's display name.</param>
        /// <param name="color">RGBA color of the marker's vertical line.</param>
        /// <param name="width">Stroke width in pixels of the marker's vertical line.</param>
        protected GridMarker(string name, uint color, int width) {
            Name = name;
            Color = color;
            Width = width;
        }
    }
}
