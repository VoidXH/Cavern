using System;
using System.Collections.Generic;

using Cavern.QuickEQ.Graphing.Overlays.Markers;

namespace Cavern.QuickEQ.Graphing.Overlays {
    /// <summary>
    /// Draws a grid over the graph with named markers as vertical lines at percentage positions of the graph's width.
    /// </summary>
    public class GridWithMarkers : Grid {
        /// <summary>
        /// The percentage-position markers drawn as vertical lines over the grid.
        /// </summary>
        public List<GridPercentMarker> Markers { get; } = new List<GridPercentMarker>();

        /// <summary>
        /// Draws a grid over the graph with markers at percentage positions of the graph's width.
        /// </summary>
        /// <param name="borderWidth">Border line stroke width</param>
        /// <param name="gridWidth">Inner line stroke width</param>
        /// <param name="color">RGBA color of the line</param>
        /// <param name="xSteps">Number of intermediate columns drawn, additional to the borders</param>
        /// <param name="ySteps">Number of intermediate rows drawn, additional to the borders</param>
        public GridWithMarkers(int borderWidth, int gridWidth, uint color, int xSteps, int ySteps) : base(borderWidth, gridWidth, color, xSteps, ySteps) { }

        /// <inheritdoc/>
        public override void DrawOn(DrawableMeasurement target) {
            foreach (GridPercentMarker marker in Markers) {
                marker.DrawOn(target);
            }
            base.DrawOn(target);
        }
    }
}
