using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;

using Cavern.WPF.Controls.Graphics;

using Path = System.Windows.Shapes.Path;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace Cavern.WPF.Controls;

/// <summary>
/// A <see cref="GroupBox"/> whose content area can be collapsed.
/// </summary>
public partial class CollapsibleGroupBox : GroupBox {
    /// <summary>
    /// Identifies the <see cref="IsExpanded"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(nameof(IsExpanded), typeof(bool),
        typeof(CollapsibleGroupBox), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsExpandedChanged));

    /// <summary>
    /// Identifies the <see cref="ContentHeight"/> dependency property, animated while expanding/collapsing.
    /// </summary>
    public static readonly DependencyProperty ContentHeightProperty = DependencyProperty.Register(nameof(ContentHeight), typeof(double),
        typeof(CollapsibleGroupBox), new PropertyMetadata(0d, OnContentHeightChanged));

    /// <summary>
    /// The content area is currently expanded.
    /// </summary>
    public bool IsExpanded {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    /// <summary>
    /// Current animated height of the content row (0 when fully collapsed).
    /// </summary>
    public double ContentHeight {
        get => (double)GetValue(ContentHeightProperty);
        set => SetValue(ContentHeightProperty, value);
    }

    /// <summary>
    /// Raised when the collapsed/expanded state changes.
    /// </summary>
    public event RoutedEventHandler CollapsedChanged;

    /// <summary>
    /// The content row definition of the built-in template.
    /// </summary>
    RowDefinition contentRow;

    /// <summary>
    /// The arrow glyph Path inside the toggle button's template.
    /// </summary>
    Path arrow;

    /// <summary>
    /// The collapse/expand toggle button of the built-in template.
    /// </summary>
    ToggleButton toggleButton;

    /// <summary>
    /// A <see cref="GroupBox"/> whose content area can be collapsed.
    /// </summary>
    public CollapsibleGroupBox() {
        Assembly assembly = typeof(CollapsibleGroupBox).Assembly;
        using Stream stream = assembly.GetManifestResourceStream("Cavern.WPF.Controls.CollapsibleGroupBoxTemplate.xaml") ??
            throw new InvalidOperationException("CollapsibleGroupBoxTemplate.xaml was not found as an embedded resource.");
        ResourceDictionary dictionary = (ResourceDictionary)WpfXamlReader.Load(stream);
        ControlTemplate template = (ControlTemplate)dictionary["CollapsibleGroupBoxTemplate"];
        template.TargetType = typeof(CollapsibleGroupBox);
        Template = template;
    }

    /// <summary>
    /// A <see cref="GroupBox"/> whose content area can be collapsed.
    /// </summary>
    static CollapsibleGroupBox() {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(CollapsibleGroupBox), new FrameworkPropertyMetadata(typeof(CollapsibleGroupBox)));
        HeaderProperty.OverrideMetadata(typeof(CollapsibleGroupBox), new FrameworkPropertyMetadata(null, OnHeaderChanged));
        ContentProperty.OverrideMetadata(typeof(CollapsibleGroupBox), new FrameworkPropertyMetadata(null, OnContentChanged));
    }

    /// <summary>
    /// React to <see cref="ContentHeight"/> changing: apply it to the content row as a fixed height.
    /// </summary>
    static void OnContentHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) {
        CollapsibleGroupBox self = (CollapsibleGroupBox)d;
        self.contentRow?.SetValue(RowDefinition.HeightProperty, new GridLength((double)e.NewValue, GridUnitType.Pixel));
    }

    /// <summary>
    /// React to <see cref="Header"/> changing: keep the header presenter in sync.
    /// </summary>
    static void OnHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) {
        CollapsibleGroupBox self = (CollapsibleGroupBox)d;
        if (self.GetTemplateChild("HeaderPresenter") is ContentPresenter headerPresenter) {
            headerPresenter.Content = e.NewValue;
        }
    }

    /// <summary>
    /// React to <see cref="Content"/> changing: keep the content presenter in sync.
    /// </summary>
    static void OnContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) {
        CollapsibleGroupBox self = (CollapsibleGroupBox)d;
        if (self.GetTemplateChild("ContentPresenter") is ContentPresenter contentPresenter) {
            contentPresenter.Content = e.NewValue;
        }
    }

    /// <summary>
    /// React to the <see cref="IsExpanded"/> property changing.
    /// </summary>
    static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) {
        CollapsibleGroupBox self = (CollapsibleGroupBox)d;
        self.ApplyCollapseState();
        self.CollapsedChanged?.Invoke(self, new RoutedEventArgs());
    }

    /// <summary>
    /// Apply the template and wire up the collapse button / initial state.
    /// </summary>
    public override void OnApplyTemplate() {
        base.OnApplyTemplate();

        if (toggleButton != null) {
            toggleButton.Checked -= OnToggleChanged;
            toggleButton.Unchecked -= OnToggleChanged;
            toggleButton.Loaded -= OnToggleButtonLoaded;
        }

        contentRow = (RowDefinition)GetTemplateChild("ContentRow");
        toggleButton = (ToggleButton)GetTemplateChild("CollapseButton");
        arrow = null;

        if (GetTemplateChild("HeaderPresenter") is ContentPresenter headerPresenter) {
            headerPresenter.Content = Header;
        }
        if (GetTemplateChild("ContentPresenter") is ContentPresenter contentPresenter) {
            contentPresenter.Content = Content;
        }

        if (toggleButton != null) {
            toggleButton.Checked += OnToggleChanged;
            toggleButton.Unchecked += OnToggleChanged;
            toggleButton.Loaded += OnToggleButtonLoaded;
            toggleButton.IsChecked = IsExpanded;
        }

        ApplyCollapseState();
    }

    /// <summary>
    /// React to the collapse button being loaded: its template is now applied, so the arrow glyph can be found.
    /// </summary>
    void OnToggleButtonLoaded(object _, RoutedEventArgs e) {
        arrow = (Path)toggleButton.Template.FindName("Arrow", toggleButton);
        DrawArrow();
    }

    /// <summary>
    /// Toggle the expanded state when the arrow button is clicked.
    /// </summary>
    void OnToggleChanged(object _, RoutedEventArgs e) => IsExpanded = toggleButton.IsChecked ?? true;

    /// <summary>
    /// Show or hide the content area based on <see cref="IsExpanded"/>, animating the content row height.
    /// </summary>
    void ApplyCollapseState() {
        if (contentRow == null) {
            return;
        }

        double targetHeight = IsExpanded ? MeasureContentHeight() : 0d;
        if (targetHeight == ContentHeight) {
            contentRow.Height = new GridLength(targetHeight, GridUnitType.Pixel);
        } else {
            AnimateContentHeight(targetHeight);
        }
        UpdateArrow();
    }

    /// <summary>
    /// Measure the natural height of the content area so expansion has a real end value.
    /// </summary>
    double MeasureContentHeight() {
        FrameworkElement presenter = (FrameworkElement)GetTemplateChild("ContentPresenter");
        if (presenter == null) {
            return double.NaN;
        }

        GridLength saved = contentRow.Height;
        contentRow.Height = new GridLength(1, GridUnitType.Auto);
        presenter.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double height = presenter.DesiredSize.Height;
        contentRow.Height = saved;
        return height;
    }

    /// <summary>
    /// Animate <see cref="ContentHeight"/> to <paramref name="targetHeight"/>.
    /// </summary>
    void AnimateContentHeight(double targetHeight) {
        if (contentRow == null) {
            return;
        }

        DoubleAnimation animation = new DoubleAnimation {
            From = ContentHeight,
            To = targetHeight,
            Duration = TimeSpan.FromMilliseconds(250),
            EasingFunction = new CircleEase { EasingMode = EasingMode.EaseInOut }
        };

        Storyboard.SetTarget(animation, this);
        Storyboard.SetTargetProperty(animation, new PropertyPath(ContentHeightProperty));

        Storyboard storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        storyboard.Begin(this);
    }

    /// <summary>
    /// Point the arrow up when expanded, down when collapsed.
    /// </summary>
    void UpdateArrow() {
        if (arrow == null && toggleButton?.Template != null) {
            arrow = (Path)toggleButton.Template.FindName("Arrow", toggleButton);
        }
        if (arrow == null) {
            return;
        }
        arrow.Data = IsExpanded ? Icons.UpArrow : Icons.DownArrow;
    }

    /// <summary>
    /// Render the arrow glyph inside the toggle button.
    /// </summary>
    void DrawArrow() {
        if (arrow == null) {
            return;
        }

        arrow.Stroke = Brushes.DarkGray;
        arrow.StrokeThickness = 1.4;
        arrow.StrokeStartLineCap = PenLineCap.Round;
        arrow.StrokeEndLineCap = PenLineCap.Round;
        arrow.SnapsToDevicePixels = true;
        UpdateArrow();
    }
}
