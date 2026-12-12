using System;
using System.Runtime.CompilerServices;

namespace Cavern.QuickEQ.Graphing.Overlays {
    /// <summary>
    /// Draws a frame of a given <see cref="Width"/> over the graph.
    /// </summary>
    public class Frame : GraphOverlay {
        /// <summary>
        /// Line stroke width.
        /// </summary>
        public int Width { get; set; }

        /// <summary>
        /// RGBA color of the line.
        /// </summary>
        protected readonly uint color;

        /// <summary>
        /// Draws a frame over the graph.
        /// </summary>
        /// <param name="width">Line stroke width</param>
        /// <param name="color">RGBA color of the line</param>
        public Frame(int width, uint color) {
            Width = width;
            this.color = color;
        }

        /// <inheritdoc/>
        public override void DrawOn(DrawableMeasurement target) {
            int safeWidth = Math.Min(Width, target.Width);
            int safeHeight = Math.Min(Width, target.Height);
            DrawRow(target, 0, safeHeight, color);
            DrawRow(target, target.Height - safeWidth, safeHeight, color);
            DrawColumn(target, 0, safeWidth, color);
            DrawColumn(target, target.Width - safeWidth, safeWidth, color);
        }

        /// <summary>
        /// Draw a single row at a height <paramref name="offset"/> of a developing image.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void DrawRow(DrawableMeasurement target, int offset, int width, uint color) {
            uint[] pixels = target.Pixels;
            while (width > 0) {
                for (int y = offset * target.Width, end = y + target.Width; y < end; y++) {
                    pixels[y] = color;
                }
                offset++;
                width--;
            }
        }

        /// <summary>
        /// Draw a single column at a width <paramref name="offset"/> of a developing image.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void DrawColumn(DrawableMeasurement target, int offset, int width, uint color) {
            uint[] pixels = target.Pixels;
            while (width > 0) {
                for (int y = 0, pos = offset, step = target.Width; y < target.Height; y++) {
                    pixels[pos] = color;
                    pos += step;
                }
                offset++;
                width--;
            }
        }

        /// <summary>
        /// Draw a single dashed column at a width <paramref name="offset"/> of a developing image.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void DrawDashedColumn(GraphRenderer target, int offset, int width, int dashLength, uint color) {
            uint[] pixels = target.Pixels;
            while (width > 0) {
                for (int y = 0, pos = offset, step = target.Width; y < target.Height; y++) {
                    if (((y / dashLength) & 2) == 0) {
                        pixels[pos] = color;
                    }
                    pos += step;
                }
                offset++;
                width--;
            }
        }
    }
}