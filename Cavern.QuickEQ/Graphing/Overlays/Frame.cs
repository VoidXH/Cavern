using System;
using System.Runtime.CompilerServices;

using Cavern.QuickEQ.Graphing.Overlays.Utilities;
using Cavern.Utilities;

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
        /// Radius of the rounded corners in pixels. 0 draws sharp corners, any larger value rounds them with an arc of that radius.
        /// </summary>
        public int CornerRadius { get; set; }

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
            if (CornerRadius > 0) {
                DrawRoundedFrame(target);
                return;
            }
            int safeWidth = Math.Min(Width, target.Width);
            int safeHeight = Math.Min(Width, target.Height);
            OverlayDrawing.DrawRow(target, 0, safeHeight, color);
            OverlayDrawing.DrawRow(target, target.Height - safeWidth, safeHeight, color);
            OverlayDrawing.DrawColumn(target, 0, safeWidth, color);
            OverlayDrawing.DrawColumn(target, target.Width - safeWidth, safeWidth, color);
        }

        /// <summary>
        /// Draw the frame with its corners rounded by <see cref="CornerRadius"/> pixels: the four sides are drawn as bands that stop short of the
        /// corners, and each corner is filled with the pixels of the rounded-rectangle border arc.
        /// </summary>
        /// <param name="target">The graph image the frame is drawn onto.</param>
        void DrawRoundedFrame(DrawableMeasurement target) {
            int radius = Math.Min(CornerRadius, Math.Min(target.Width, target.Height) / 2);
            int thickness = Math.Min(Width, radius);
            int left = radius;
            int right = target.Width - 1 - radius;
            int top = radius;
            int bottom = target.Height - 1 - radius;
            OverlayDrawing.DrawRow(target, 0, thickness, color, left, right + 1);
            OverlayDrawing.DrawRow(target, target.Height - thickness, thickness, color, left, right + 1);
            OverlayDrawing.DrawColumn(target, 0, thickness, color, top, bottom + 1);
            OverlayDrawing.DrawColumn(target, target.Width - thickness, thickness, color, top, bottom + 1);
            OverlayDrawing.DrawCorner(target, radius, radius, radius, thickness, true, true, color);
            OverlayDrawing.DrawCorner(target, target.Width - 1 - radius, radius, radius, thickness, false, true, color);
            OverlayDrawing.DrawCorner(target, radius, target.Height - 1 - radius, radius, thickness, true, false, color);
            OverlayDrawing.DrawCorner(target, target.Width - 1 - radius, target.Height - 1 - radius, radius, thickness, false, false, color);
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
