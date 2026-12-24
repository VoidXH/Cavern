using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using Cavern.QuickEQ.Graphing;

namespace Cavern.WPF.Controls;

/// <summary>
/// Displays equally spaced gain labels along the left side of a graph.
/// </summary>
public class GainAxis : Canvas {
    /// <summary>
    /// Number of gain labels to display. If 0, no labels are shown.
    /// </summary>
    public int LabelCount {
        get => labelCount;
        set {
            labelCount = value;
            Width = ReserveWidth;
            UpdateLabels();
        }
    }
    int labelCount;

    /// <summary>
    /// Text color of the labels.
    /// </summary>
    public Color ForegroundColor {
        get => foregroundColor;
        set {
            foregroundColor = value;
            UpdateLabels();
        }
    }
    Color foregroundColor = Colors.Black;

    /// <summary>
    /// The renderer providing gain mapping data. May be null before initialization.
    /// </summary>
    public GraphRenderer Renderer {
        get => renderer;
        set {
            renderer = value;
            UpdateLabels();
        }
    }
    GraphRenderer renderer;

    /// <summary>
    /// Width in pixels reserved for the axis (0 when no labels are shown).
    /// </summary>
    public double ReserveWidth => LabelCount > 0 ? 55 : 0;

    /// <summary>
    /// (Re)builds the gain labels as TextBlock controls positioned inside this canvas.
    /// </summary>
    public void UpdateLabels() {
        Children.Clear();

        if (ActualHeight <= 0 || LabelCount <= 0) {
            return;
        }

        float peak = Renderer.Peak;
        float minGain = peak - Renderer.DynamicRange;
        float maxGain = peak;
        double imageHeight = ActualHeight;
        double gainScaleY = imageHeight / Math.Max(maxGain - minGain, 1e-6);

        for (int i = 0; i < LabelCount; i++) {
            double t = LabelCount == 1 ? 0 : i / (double)(LabelCount - 1);
            float gain = minGain + (maxGain - minGain) * (float)t;
            double yFromBottom = (gain - minGain) * gainScaleY;
            double y = imageHeight - yFromBottom;

            TextBlock text = new TextBlock {
                Text = gain.ToString("F1") + " dB",
                Foreground = new SolidColorBrush(foregroundColor),
            };
            text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            SetLeft(text, ReserveWidth - text.DesiredSize.Width - 4);
            double top = y - text.DesiredSize.Height / 2;
            SetTop(text, Math.Max(0, Math.Min(top, imageHeight - text.DesiredSize.Height)));
            Children.Add(text);
        }
    }
}
