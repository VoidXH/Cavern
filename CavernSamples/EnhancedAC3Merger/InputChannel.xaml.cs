using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using Cavern.Channels;
using Cavern.Format;

using VoidX.WPF;

namespace EnhancedAC3Merger;

/// <summary>
/// Single channel input mapper control. Loads a file and selects one of its channels as an output channel.
/// </summary>
public partial class InputChannel : UserControl {
    /// <summary>
    /// This input channel is assigned.
    /// </summary>
    public bool Active => SelectedFile != null;

    /// <summary>
    /// Raised when the assigned file or channel changes.
    /// </summary>
    public event EventHandler AssignmentChanged;

    /// <summary>
    /// The output channel to set with the control.
    /// </summary>
    public ReferenceChannel TargetChannel {
        get => targetChannel;
        set {
            targetChannel = value;
            channelName.Text = EnumToTitleCase.GetTitleCase(value.ToString()).Replace(" lfe", " LFE");
            channelName.Foreground = compatibleChannels.Contains(targetChannel)
                ? new SolidColorBrush(Color.FromRgb(0, 0x64, 0))
                : new SolidColorBrush(Color.FromRgb(0x8B, 0x80, 0));
        }
    }
    ReferenceChannel targetChannel;

    /// <summary>
    /// The file selected for this channel.
    /// </summary>
    public string SelectedFile { get; private set; }

    /// <summary>
    /// Index of the selected channel in the <see cref="SelectedFile"/>.
    /// </summary>
    public int SelectedChannel => channelIndex.Dispatcher.Invoke(() => channelIndex.SelectedIndex);

    /// <summary>
    /// Single channel input mapper control.
    /// </summary>
    public InputChannel() => InitializeComponent();

    /// <summary>
    /// Opens a file for selecting a channel from.
    /// </summary>
    void OpenFile(string path) {
        AudioReader reader;
        try {
            reader = AudioReader.Open(path);
            reader.ReadHeader();
        } catch (Exception ex) {
            MessageBox.Show("Importing the file failed for the following reason: " + ex.Message);
            return;
        }

        SelectedFile = path;
        AssignmentChanged?.Invoke(this, EventArgs.Empty);
        ReferenceChannel[] channels = reader.GetRenderer().GetChannels();
        channelIndex.ItemsSource = channels;
        if (channels.Contains(targetChannel)) {
            channelIndex.SelectedItem = targetChannel;
        } else {
            // Top rears are not supported by E-AC-3, but could be exported by Cavernize
            if (targetChannel == ReferenceChannel.TopSideLeft && channels.Contains(ReferenceChannel.TopRearLeft)) {
                channelIndex.SelectedItem = ReferenceChannel.TopRearLeft;
            } else if (targetChannel == ReferenceChannel.TopSideRight && channels.Contains(ReferenceChannel.TopRearRight)) {
                channelIndex.SelectedItem = ReferenceChannel.TopRearRight;
            } else {
                channelIndex.SelectedIndex = 0;
            }
        }
        reader.Dispose();
    }

    /// <summary>
    /// Raised when the selected target channel changes.
    /// </summary>
    void ChannelChanged(object _, SelectionChangedEventArgs e) => AssignmentChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Opens a file for selecting a channel from.
    /// </summary>
    void OpenFile(object _, RoutedEventArgs e) {
        OpenFileDialog opener = new OpenFileDialog {
            Filter = "Supported input files|" + AudioReader.filter
        };
        if (opener.ShowDialog().Value) {
            OpenFile(Settings.Default.lastFile = opener.FileName);
        }
    }

    /// <summary>
    /// Uses the file opened the last time clicking another channel's &quot;Open file&quot; button.
    /// </summary>
    void LastFile(object _, RoutedEventArgs e) {
        if (string.IsNullOrEmpty(Settings.Default.lastFile)) {
            MainWindow.Error("No file was opened before.");
        } else {
            OpenFile(Settings.Default.lastFile);
        }
    }

    /// <summary>
    /// Display the referenced channel on string conversion.
    /// </summary>
    public override string ToString() => channelName.Text;

    /// <summary>
    /// Channels that work on every device: bed plus rears, wides, and top fronts.
    /// </summary>
    static readonly ReferenceChannel[] compatibleChannels = [
        ReferenceChannel.FrontLeft, ReferenceChannel.FrontRight, ReferenceChannel.FrontCenter,
        ReferenceChannel.ScreenLFE, ReferenceChannel.SideLeft, ReferenceChannel.SideRight,
        ReferenceChannel.RearLeft, ReferenceChannel.RearRight,
        ReferenceChannel.WideLeft, ReferenceChannel.WideRight,
        ReferenceChannel.TopFrontLeft, ReferenceChannel.TopFrontRight
    ];
}
