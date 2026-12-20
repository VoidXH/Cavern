using System.Windows;

using Cavern.QuickEQ.Graphing;
using Cavern.QuickEQ.Graphing.Overlays;

namespace Cavern.WPF.Controls {
    /// <summary>
    /// Displays a single waveform up to 0 dB FS, inheriting from <see cref="GraphRendererControl"/>.
    /// </summary>
    public class WaveformRendererControl : GraphRendererControl {
        /// <summary>
        /// Creates a new instance of the control with no waveform loaded.
        /// </summary>
        public WaveformRendererControl() {
            InitializeComponent();
            Overlay = new Frame(1, 0xFF000000);
        }

        /// <summary>
        /// Every waveform added to this control, in order, with its color and legend name.
        /// Tracked so each can be rescaled to the renderer's width whenever the renderer is recreated.
        /// </summary>
        readonly List<(float[] Waveform, uint Color, string Name)> waveforms = [];

        /// <summary>
        /// Create a <see cref="WaveformRenderer"/> instead of the default <see cref="GraphRenderer"/>.
        /// </summary>
        /// <param name="width">Width in pixels.</param>
        /// <param name="height">Height in pixels.</param>
        protected override GraphRenderer CreateRenderer(int width, int height) => new WaveformRenderer(width, height) {
            Overlay = Overlay
        };

        /// <summary>
        /// Add a new waveform with no legend entry and redraw.
        /// </summary>
        /// <param name="waveform">The waveform samples to display.</param>
        /// <param name="color">ARGB color of the waveform.</param>
        public void AddWaveform(float[] waveform, uint color) => AddWaveform(waveform, color, null);

        /// <summary>
        /// Add a new waveform and redraw.
        /// </summary>
        /// <param name="waveform">The waveform samples to display.</param>
        /// <param name="color">ARGB color of the waveform.</param>
        /// <param name="name">Optional legend name for the waveform.</param>
        public void AddWaveform(float[] waveform, uint color, string name) {
            waveforms.Add((waveform, color, name));
            AddWaveformToRenderer(waveform, color, name);
        }

        /// <summary>
        /// Add the waveform to the renderer and legend, then redraw. Does not track the waveform for rescaling.
        /// </summary>
        /// <param name="waveform">The waveform samples to display.</param>
        /// <param name="color">ARGB color of the waveform.</param>
        /// <param name="name">Optional legend name for the waveform.</param>
        void AddWaveformToRenderer(float[] waveform, uint color, string name) {
            RenderedCurve curve = ((WaveformRenderer)Renderer).AddWaveform(waveform, color);
            AddLegendEntry(curve, name);
            Invalidate();
        }

        /// <summary>
        /// When the control is resized, the base recreates the renderer at the new size but re-adds the old, already-downsampled curves.
        /// Re-add every tracked waveform so each is rescaled to the new width.
        /// </summary>
        /// <param name="sizeInfo">The new size of the control.</param>
        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo) {
            base.OnRenderSizeChanged(sizeInfo);
            if (waveforms.Count > 0) {
                Clear();
                for (int i = 0, c = waveforms.Count; i < c; i++) {
                    (float[] waveform, uint color, string name) = waveforms[i];
                    AddWaveformToRenderer(waveform, color, name);
                }
            }
        }
    }
}
