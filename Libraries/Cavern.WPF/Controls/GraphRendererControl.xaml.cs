using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

using Cavern.QuickEQ.Equalization;
using Cavern.QuickEQ.Graphing;
using Cavern.QuickEQ.Graphing.Overlays;
using Cavern.WPF.Controls.Models;
using Cavern.WPF.Utils;

namespace Cavern.WPF.Controls;

/// <summary>
/// Displays one or more <see cref="Equalizer"/> filters.
/// </summary>
public partial class GraphRendererControl : UserControl {
    /// <summary>
    /// The background of the displayed graph.
    /// </summary>
    public GraphOverlay Overlay {
        get => overlay;
        set {
            overlay = value;
            InvalidateSettings(!DummyRenderer);
        }
    }
    GraphOverlay overlay = new LogScaleGrid(2, 1, 0xFF000000, 9);

    /// <summary>
    /// Text color of all labels.
    /// </summary>
    public Color ForegroundColor {
        get => foregroundColor;
        set {
            foregroundColor = value;
            gainAxis.ForegroundColor = value;
            frequencyAxis.ForegroundColor = value;
        }
    }
    Color foregroundColor = Colors.Black;

    /// <summary>
    /// Number of gain labels shown on the left side of the graph. If 0, no labels are displayed.
    /// </summary>
    public int GainLabels {
        get => gainAxis.LabelCount;
        set => gainAxis.LabelCount = value;
    }

    /// <summary>
    /// Number of frequency labels shown on the bottom side of the graph. If 0, no labels are displayed.
    /// </summary>
    public int FrequencyLabels {
        get => frequencyAxis.LabelCount;
        set => frequencyAxis.LabelCount = value;
    }

    /// <summary>
    /// Difference between the top and bottom of the graph in decibels.
    /// </summary>
    public float DynamicRange {
        get => dynamicRange;
        set {
            dynamicRange = value;
            InvalidateSettings(!DummyRenderer);
        }
    }
    float dynamicRange = 50;

    /// <summary>
    /// Value at the top of the graph in decibels.
    /// </summary>
    public float Peak {
        get => peak;
        set {
            peak = value;
            InvalidateSettings(!DummyRenderer);
        }
    }
    float peak = 25;

    /// <summary>
    /// Cavern's internal graph rendering engine.
    /// </summary>
    protected GraphRenderer Renderer { get; private set; }

    /// <summary>
    /// The renderer should not be redrawn, because we're in the initial dummy stage for initialization.
    /// </summary>
    protected bool DummyRenderer => Renderer.Width == 1 && Renderer.Height == 1;

    /// <summary>
    /// All displayed curves referencing the current <see cref="Renderer"/>, with their legend names.
    /// </summary>
    readonly List<(RenderedCurve Curve, string Name)> curves = [];

    /// <summary>
    /// Show a legend of the named curves.
    /// </summary>
    public bool ShowLegend {
        get => showLegend;
        set {
            showLegend = value;
            UpdateLegendVisibility();
        }
    }
    bool showLegend;

    /// <summary>
    /// Displays one or more <see cref="Equalizer"/> filters.
    /// </summary>
    public GraphRendererControl() {
        InitializeComponent();
        Renderer = CreateRenderer(1, 1);
    }

    /// <summary>
    /// Add a curve with an ARGB color.
    /// </summary>
    /// <returns>Index of the curve that can be used in <see cref="Invalidate(int)"/>.</returns>
    public int AddCurve(Equalizer curve, uint color) => AddCurve(curve, color, null);

    /// <summary>
    /// Add a curve with an ARGB color and a <paramref name="name"/> to display in the legend.
    /// </summary>
    /// <returns>Index of the curve that can be used in <see cref="Invalidate(int)"/>.</returns>
    public int AddCurve(Equalizer curve, uint color, string name) {
        curves.Add((Renderer.AddCurve(curve, color), name));
        UpdateLegend();
        Invalidate();
        return curves.Count - 1;
    }

    /// <summary>
    /// Remove all displayed curves.
    /// </summary>
    public void Clear() {
        curves.Clear();
        Renderer.Clear();
        UpdateLegend();
        Invalidate();
    }

    /// <summary>
    /// Set the <see cref="Renderer"/>'s peak and dynamic range to match the maximum displayed gain.
    /// </summary>
    public void Normalize() {
        Renderer.Normalize();
        float oldPeak = Renderer.Peak;
        float oldDynamicRange = Renderer.DynamicRange;
        Peak = oldPeak;
        DynamicRange = oldDynamicRange;
        InvalidateImage();
    }

    /// <summary>
    /// When a curve at a given <paramref name="index"/> has changed, update its drawn curve.
    /// </summary>
    public void Invalidate(int index) {
        curves[index].Curve.Update(true);
        InvalidateImage();
    }

    /// <summary>
    /// Update all data related to the graph and redraw.
    /// </summary>
    public void Invalidate() {
        for (int i = 0, c = curves.Count - 1; i <= c; i++) {
            curves[i].Curve.Update(i == c);
        }
        InvalidateImage();
    }

    /// <summary>
    /// Update the displayed graph when a curve was added, changed, or removed.
    /// </summary>
    protected void InvalidateImage() => image.Source = Renderer.ToBitmapSource();

    /// <summary>
    /// Create the renderer of a given size, used on initialization and resize. Overridable to use a derived renderer type.
    /// </summary>
    /// <param name="width">Width in pixels.</param>
    /// <param name="height">Height in pixels.</param>
    protected virtual GraphRenderer CreateRenderer(int width, int height) => new GraphRenderer(width, height);

    /// <summary>
    /// Update the graphing settings and optionally <paramref name="redraw"/> the graph.
    /// </summary>
    protected virtual void InvalidateSettings(bool redraw) {
        Renderer.DynamicRange = DynamicRange;
        Renderer.Peak = Peak;
        Renderer.Overlay = Overlay; // Keep it last, or renders on every setting assignment

        gainAxis.Renderer = Renderer;
        frequencyAxis.Renderer = Renderer;
        frequencyAxis.LeftOffset = gainAxis.ReserveWidth;

        if (redraw) {
            Invalidate();
        }
    }

    /// <summary>
    /// Keep the graph's size at the control resolution.
    /// </summary>
    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo) {
        base.OnRenderSizeChanged(sizeInfo);

        double gainWidth = gainAxis.ReserveWidth;
        double freqHeight = frequencyAxis.ReserveHeight;
        double imageWidth = sizeInfo.NewSize.Width - gainWidth;
        double imageHeight = sizeInfo.NewSize.Height - freqHeight;

        Renderer = CreateRenderer((int)(imageWidth + .5), (int)(imageHeight + .5));
        gainAxis.Height = imageHeight;
        frequencyAxis.LeftOffset = gainWidth;

        InvalidateSettings(false);
        for (int i = 0, c = curves.Count; i < c; i++) {
            (RenderedCurve curve, string name) = curves[i];
            curves[i] = (Renderer.AddCurve(curve.Curve, curve.Color), name);
        }
        Invalidate();
    }

    /// <summary>
    /// Add an already-rendered curve to the legend with the given name.
    /// </summary>
    /// <param name="curve">The rendered curve to track.</param>
    /// <param name="name">The legend name, or null to not display it.</param>
    protected void AddLegendEntry(RenderedCurve curve, string name) {
        curves.Add((curve, name));
        UpdateLegend();
    }

    /// <summary>
    /// Update the legend with the names and colors of the displayed curves.
    /// </summary>
    void UpdateLegend() {
        List<LegendEntry> entries = [];
        foreach ((RenderedCurve curve, string name) in curves) {
            if (name != null) {
                entries.Add(new LegendEntry(name, new SolidColorBrush(ColorUtils.ToColor(curve.Color))));
            }
        }
        legend.ItemsSource = entries;
        UpdateLegendVisibility();
    }

    /// <summary>
    /// Update the legend's visibility: shown when requested and there are named curves.
    /// </summary>
    void UpdateLegendVisibility() {
        Visibility visibility = showLegend && legend.Items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        legend.Visibility = visibility;
        legendBorder.Visibility = visibility;
    }
}
