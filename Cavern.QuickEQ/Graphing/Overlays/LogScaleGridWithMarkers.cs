using System;
using System.Collections.Generic;

using Cavern.QuickEQ.Graphing.Overlays.Markers;

namespace Cavern.QuickEQ.Graphing.Overlays {
    /// <summary>
    /// Draws a grid over the graph with a gridline at every increment of the highest local value, plus named frequency markers as vertical lines.
    /// </summary>
    public class LogScaleGridWithMarkers : LogScaleGrid {
        /// <summary>
        /// The frequency markers drawn as vertical lines over the grid.
        /// </summary>
        public List<GridFrequencyMarker> Markers { get; } = new List<GridFrequencyMarker>();

        /// <summary>
        /// Draws a grid over the graph with a gridline at every increment of the highest local value, plus frequency markers.
        /// </summary>
        /// <param name="borderWidth">Border line stroke width</param>
        /// <param name="gridWidth">Inner line stroke width</param>
        /// <param name="color">RGBA color of the line</param>
        /// <param name="ySteps">Number of intermediate rows drawn</param>
        public LogScaleGridWithMarkers(int borderWidth, int gridWidth, uint color, int ySteps) : base(borderWidth, gridWidth, color, ySteps) { }

        /// <inheritdoc/>
        public override void DrawOn(DrawableMeasurement target) {
            foreach (GridFrequencyMarker marker in Markers) {
                marker.DrawOn(target);
            }
            base.DrawOn(target);
        }
    }
}
