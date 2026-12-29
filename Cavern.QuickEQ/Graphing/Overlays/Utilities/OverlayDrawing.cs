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
        public static void DrawRow(DrawableMeasurement target, int offset, int width, uint color) => DrawRow(target, offset, width, color, 0, target.Width);

        /// <summary>
        /// Draw a single row at a height <paramref name="offset"/> of a developing image, limited to a range of columns.
        /// </summary>
        /// <param name="target">The graph image the row is drawn onto.</param>
        /// <param name="offset">The row offset to start drawing at.</param>
        /// <param name="width">The number of rows to draw.</param>
        /// <param name="color">RGBA color of the row.</param>
        /// <param name="startX">First column to draw, clamped to the image.</param>
        /// <param name="endX">One past the last column to draw, clamped to the image.</param>
        public static void DrawRow(DrawableMeasurement target, int offset, int width, uint color, int startX, int endX) {
            uint[] pixels = target.Pixels;
            int rowWidth = target.Width;
            int lastRow = Math.Min(offset + width, target.Height);
            int from = Math.Min(Math.Max(startX, 0), rowWidth);
            int to = Math.Min(Math.Max(endX, 0), rowWidth);
            for (int y = Math.Max(offset, 0); y < lastRow; y++) {
                int rowStart = y * rowWidth;
                for (int x = from; x < to; x++) {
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
        public static void DrawColumn(DrawableMeasurement target, int offset, int width, uint color) => DrawColumn(target, offset, width, color, 0, target.Height);

        /// <summary>
        /// Draw a single column at a width <paramref name="offset"/> of a developing image, limited to a range of rows.
        /// </summary>
        /// <param name="target">The graph image the column is drawn onto.</param>
        /// <param name="offset">The column offset to start drawing at.</param>
        /// <param name="width">The number of columns to draw.</param>
        /// <param name="color">RGBA color of the column.</param>
        /// <param name="startY">First row to draw, clamped to the image.</param>
        /// <param name="endY">One past the last row to draw, clamped to the image.</param>
        public static void DrawColumn(DrawableMeasurement target, int offset, int width, uint color, int startY, int endY) {
            uint[] pixels = target.Pixels;
            int rowWidth = target.Width;
            int lastColumn = Math.Min(offset + width, rowWidth);
            int from = Math.Min(Math.Max(startY, 0), target.Height);
            int to = Math.Min(Math.Max(endY, 0), target.Height);
            for (int x = Math.Max(offset, 0); x < lastColumn; x++) {
                for (int y = from, pos = x + from * rowWidth; y < to; y++, pos += rowWidth) {
                    pixels[pos] = color;
                }
            }
        }

        /// <summary>
        /// Draw one rounded corner of a frame, antialiased.
        /// </summary>
        /// <param name="target">The graph image the corner is drawn onto.</param>
        /// <param name="centerX">X coordinate of the arc's center.</param>
        /// <param name="centerY">Y coordinate of the arc's center.</param>
        /// <param name="outerRadius">Outer radius of the border arc.</param>
        /// <param name="thickness">Stroke width of the border arc.</param>
        /// <param name="leftSide">True when the corner is on the left, false when on the right.</param>
        /// <param name="topSide">True when the corner is on the top, false when on the bottom.</param>
        /// <param name="color">RGBA color of the corner arc.</param>
        public static void DrawCorner(DrawableMeasurement target, int centerX, int centerY, int outerRadius, int thickness, bool leftSide, bool topSide, uint color) {
            int innerRadius = outerRadius - thickness;
            int innerSquared = innerRadius * innerRadius * 9;
            int outerSquared = outerRadius * outerRadius * 9;
            int startX = leftSide ? 0 : centerX;
            int endX = leftSide ? centerX + 1 : target.Width;
            int startY = topSide ? 0 : centerY;
            int endY = topSide ? centerY + 1 : target.Height;
            uint[] pixels = target.Pixels;
            int rowWidth = target.Width;
            for (int y = startY; y < endY; y++) {
                int baseDy = (y - centerY) * 3;
                int rowStart = y * rowWidth;
                for (int x = startX; x < endX; x++) {
                    int baseDx = (x - centerX) * 3;
                    int covered = 0;
                    int outside = 0;
                    for (int sy = 0; sy < 3; sy++) {
                        int dy = baseDy + sy - 1;
                        int dySquared = dy * dy;
                        for (int sx = 0; sx < 3; sx++) {
                            int dx = baseDx + sx - 1;
                            int distanceSquared = dx * dx + dySquared;
                            if (distanceSquared >= innerSquared && distanceSquared <= outerSquared) {
                                covered++;
                            } else if (distanceSquared > outerSquared) {
                                outside++;
                            }
                        }
                    }
                    int index = rowStart + x;
                    if (covered == 0) {
                        if (outside == 9) {
                            pixels[index] = 0;
                        }
                        continue;
                    }
                    if (covered == 9) {
                        pixels[index] = color;
                        continue;
                    }

                    // Alpha-blend the frame color over the existing pixel by the covered fraction (covered / 9)
                    uint existing = pixels[index];
                    uint existingAlpha = (existing >> 24) & 0xFF;
                    uint sourceAlpha = (uint)((covered * 255) / 9);
                    uint outAlpha = sourceAlpha + existingAlpha * (255 - sourceAlpha) / 255;
                    uint outR = BlendChannel((color >> 16) & 0xFF, (existing >> 16) & 0xFF, sourceAlpha, existingAlpha, outAlpha);
                    uint outG = BlendChannel((color >> 8) & 0xFF, (existing >> 8) & 0xFF, sourceAlpha, existingAlpha, outAlpha);
                    uint outB = BlendChannel(color & 0xFF, existing & 0xFF, sourceAlpha, existingAlpha, outAlpha);
                    pixels[index] = (outAlpha << 24) | (outR << 16) | (outG << 8) | outB;
                }
            }
        }

        /// <summary>
        /// Blend one color channel of the frame over the existing pixel using the source-over formula, so a fully covered channel keeps the frame
        /// color and a partially covered one fades toward the existing pixel.
        /// </summary>
        /// <param name="source">The frame's channel value (0-255).</param>
        /// <param name="destination">The existing pixel's channel value (0-255).</param>
        /// <param name="sourceAlpha">The frame's blend alpha (0-255).</param>
        /// <param name="destinationAlpha">The existing pixel's alpha (0-255).</param>
        /// <param name="outAlpha">The resulting alpha (0-255).</param>
        /// <returns>The blended channel value (0-255).</returns>
        static uint BlendChannel(uint source, uint destination, uint sourceAlpha, uint destinationAlpha, uint outAlpha) {
            if (outAlpha == 0) {
                return 0;
            }
            uint contribution = source * sourceAlpha + destination * destinationAlpha * (255 - sourceAlpha) / 255;
            return Math.Min(contribution / outAlpha, 255);
        }
    }
}
