using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using Cavern.QuickEQ.Graphing;
using Cavern.Utilities;

namespace Cavern.WPF.Controls;

/// <summary>
/// Displays equally spaced frequency labels along the bottom side of a graph.
/// Values may be interpreted on a log scale when the measurement is logarithmic.
/// </summary>
public class FrequencyAxis : Canvas {
    /// <summary>
    /// Number of frequency labels to display. If 0, no labels are shown.
    /// </summary>
    public int LabelCount {
        get => labelCount;
        set {
            labelCount = value;
            Height = ReserveHeight;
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
    /// The renderer providing frequency mapping data. May be null before initialization.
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
    /// Height in pixels reserved for the axis (0 when no labels are shown).
    /// </summary>
    public double ReserveHeight => LabelCount > 0 ? 20 : 0;

    /// <summary>
    /// Horizontal offset applied to each label, e.g. the width reserved for the gain axis.
    /// </summary>
    public double LeftOffset { get; set; }

    /// <summary>
    /// Formats a frequency for display, using kHz above 1000 Hz.
    /// </summary>
    static string FormatFrequency(float frequency) => frequency >= 1000
        ? (frequency / 1000).ToString("0.# kHz")
        : frequency.ToString("0 Hz");

    /// <summary>
    /// (Re)builds the frequency labels as TextBlock controls positioned inside this canvas.
    /// </summary>
    public void UpdateLabels() {
        Children.Clear();

        if (ActualWidth <= 0 || LabelCount <= 0 || Renderer == null) {
            return;
        }

        bool logarithmic = Renderer.Logarithmic;
        float startFrequency = Renderer.StartFrequency;
        float endFrequency = Renderer.EndFrequency;

        for (int i = 0; i < LabelCount; i++) {
            double t = LabelCount == 1 ? 0 : i / (double)(LabelCount - 1);
            float frequency = logarithmic ? (float)QMath.Lorp(startFrequency, endFrequency, t) : QMath.Lerp(startFrequency, endFrequency, (float)t);
            double x = Renderer.GetWidthAt(frequency);

            TextBlock text = new TextBlock {
                Text = FormatFrequency(frequency),
                Foreground = new SolidColorBrush(foregroundColor),
            };
            text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double labelWidth = text.DesiredSize.Width;
            double left = LeftOffset + x - labelWidth / 2;
            SetLeft(text, Math.Max(0, Math.Min(left, ActualWidth - labelWidth)));
            SetTop(text, 0);
            Children.Add(text);
        }
    }
}
