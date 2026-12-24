using System;

namespace Cavern.QuickEQ.Graphing.Overlays.Utilities {
    /// <summary>
    /// Drawing helpers used by graph overlays to draw rows and columns onto a <see cref="DrawableMeasurement"/>.
    /// </summary>
    public static class OverlayDrawing {
        /// <summary>
        /// Draw a single row at a height <paramref name="offset"/> of a developing image.
        /// </summary>
        /// <param name="target">The graph image the row is drawn onto.</param>
        /// <param name="offset">The row offset to start drawing at.</param>
        /// <param name="width">The number of rows to draw.</param>
        /// <param name="color">RGBA color of the row.</param>
        public static void DrawRow(DrawableMeasurement target, int offset, int width, uint color) {
            uint[] pixels = target.Pixels;
            int rowWidth = target.Width;
            int lastRow = Math.Min(offset + width, target.Height);
            for (int y = Math.Max(offset, 0); y < lastRow; y++) {
                int rowStart = y * rowWidth;
                for (int x = 0; x < rowWidth; x++) {
                    pixels[rowStart + x] = color;
                }
            }
        }

        /// <summary>
        /// Draw a single column at a width <paramref name="offset"/> of a developing image.
        /// </summary>
        /// <param name="target">The graph image the column is drawn onto.</param>
        /// <param name="offset">The column offset to start drawing at.</param>
        /// <param name="width">The number of columns to draw.</param>
        /// <param name="color">RGBA color of the column.</param>
        public static void DrawColumn(DrawableMeasurement target, int offset, int width, uint color) {
            uint[] pixels = target.Pixels;
            int rowWidth = target.Width;
            int lastColumn = Math.Min(offset + width, rowWidth);
            for (int x = Math.Max(offset, 0); x < lastColumn; x++) {
                for (int y = 0, pos = x; y < target.Height; y++) {
                    pixels[pos] = color;
                    pos += rowWidth;
                }
            }
        }
    }
}
