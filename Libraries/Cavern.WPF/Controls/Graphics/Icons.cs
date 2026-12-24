using System.Windows;
using System.Windows.Media;

namespace Cavern.WPF.Controls.Graphics;

/// <summary>
/// Shared icon collection.
/// </summary>
public static class Icons {
    /// <summary>
    /// Arrow pointing up.
    /// </summary>
    public static readonly StreamGeometry UpArrow = MakeArrow(0, 5, 4, 1, 8, 5);

    /// <summary>
    /// Arrow pointing down.
    /// </summary>
    public static readonly StreamGeometry DownArrow = MakeArrow(0, 1, 4, 5, 8, 1);

    /// <summary>
    /// Create an arrow icon.
    /// </summary>
    public static StreamGeometry MakeArrow(double x1, double y1, double x2, double y2, double x3, double y3) {
        StreamGeometry geometry = new();
        using (StreamGeometryContext ctx = geometry.Open()) {
            ctx.BeginFigure(new Point(x1, y1), isFilled: false, isClosed: false);
            ctx.LineTo(new Point(x2, y2), isStroked: true, isSmoothJoin: false);
            ctx.LineTo(new Point(x3, y3), isStroked: true, isSmoothJoin: false);
        }
        geometry.Freeze();
        return geometry;
    }
}
