using System.Windows;

using Cavern.QuickEQ.Graphing;
using Cavern.QuickEQ.Measurement;

using WindowFunction = Cavern.QuickEQ.Window;

namespace Cavern.WPF.Controls {
    /// <summary>
    /// Displays an impulse response as a waterfall of windowed time slots.
    /// </summary>
    public class WaterfallRendererControl : GraphRendererControl {
        /// <summary>
        /// Total number of samples per time slot.
        /// </summary>
        public int WindowLength {
            get => windowLength;
            set {
                windowLength = value;
                InvalidateSettings(!DummyRenderer);
            }
        }
        int windowLength = 16384;

        /// <summary>
        /// How many windowed samples are processed before the temporal center.
        /// </summary>
        public int LeftWindowLength {
            get => leftWindowLength;
            set {
                leftWindowLength = value;
                InvalidateSettings(!DummyRenderer);
            }
        }
        int leftWindowLength = 25;

        /// <summary>
        /// Windowing function applied at the start of every time slot.
        /// </summary>
        public WindowFunction LeftWindowFunction {
            get => leftWindowFunction;
            set {
                leftWindowFunction = value;
                InvalidateSettings(!DummyRenderer);
            }
        }
        WindowFunction leftWindowFunction = WindowFunction.Tukey;

        /// <summary>
        /// Windowing function applied at the end of every time slot.
        /// </summary>
        public WindowFunction RightWindowFunction {
            get => rightWindowFunction;
            set {
                rightWindowFunction = value;
                InvalidateSettings(!DummyRenderer);
            }
        }
        WindowFunction rightWindowFunction = WindowFunction.Tukey;

        /// <summary>
        /// Difference between waterfall time slots in samples.
        /// </summary>
        public virtual int Jump {
            get => jump;
            set {
                jump = value;
                InvalidateSettings(!DummyRenderer);
            }
        }
        int jump = Listener.DefaultSampleRate / 1000;

        /// <summary>
        /// Total number of time slots displayed.
        /// </summary>
        public virtual int TimeSlotCount {
            get => timeSlotCount;
            set {
                timeSlotCount = value;
                InvalidateSettings(!DummyRenderer);
            }
        }
        int timeSlotCount = 30;

        /// <summary>
        /// Method used to determine the delay (peak) position of the impulse response.
        /// </summary>
        public DelayDeterminationType DelayDetermination {
            get => delayDetermination;
            set {
                delayDetermination = value;
                InvalidateSettings(!DummyRenderer);
            }
        }
        DelayDeterminationType delayDetermination = DelayDeterminationType.ImpulsePeak;

        /// <summary>
        /// Smoothing window width in octaves at the beginning of each frequency response.
        /// </summary>
        public double StartSmoothing {
            get => startSmoothing;
            set {
                startSmoothing = value;
                InvalidateSettings(!DummyRenderer);
            }
        }
        double startSmoothing = 1 / 12.0;

        /// <summary>
        /// Smoothing window width in octaves at the end of each frequency response.
        /// </summary>
        public double EndSmoothing {
            get => endSmoothing;
            set {
                endSmoothing = value;
                InvalidateSettings(!DummyRenderer);
            }
        }
        double endSmoothing = 1 / 3.0;

        /// <summary>
        /// ARGB color drawn at the first time slot.
        /// </summary>
        public uint StartColor {
            get => startColor;
            set {
                startColor = value;
                InvalidateSettings(!DummyRenderer);
            }
        }
        uint startColor = 0xFF0000FF;

        /// <summary>
        /// ARGB color drawn at the last time slot.
        /// </summary>
        public uint EndColor {
            get => endColor;
            set {
                endColor = value;
                InvalidateSettings(!DummyRenderer);
            }
        }
        uint endColor = 0xFFFF0000;

        /// <summary>
        /// Set all curves relative to the first one.
        /// </summary>
        public bool Linearize {
            get => linearize;
            set {
                linearize = value;
                InvalidateSettings(!DummyRenderer);
            }
        }
        bool linearize;

        /// <summary>
        /// Cast reference to the underlying <see cref="WaterfallRenderer"/>.
        /// </summary>
        WaterfallRenderer Waterfall => (WaterfallRenderer)Renderer;

        /// <summary>
        /// Creates a new instance of the control with no impulse response loaded.
        /// </summary>
        public WaterfallRendererControl() => InitializeComponent();

        /// <summary>
        /// Take an <paramref name="impulse"/> response to be displayed and redraws the control.
        /// </summary>
        public void SetImpulseResponse(float[] impulse, int sampleRate) {
            Waterfall.SetImpulseResponse(impulse, sampleRate);
            Peak = Waterfall.Peak;
            InvalidateSettings(true);
        }

        /// <inheritdoc/>
        protected override GraphRenderer CreateRenderer(int width, int height) => new WaterfallRenderer(width, height);

        /// <inheritdoc/>
        protected override void InvalidateSettings(bool redraw) {
            if (Renderer is WaterfallRenderer waterfall) {
                waterfall.WindowLength = WindowLength;
                waterfall.LeftWindowLength = LeftWindowLength;
                waterfall.LeftWindowFunction = LeftWindowFunction;
                waterfall.RightWindowFunction = RightWindowFunction;
                waterfall.Jump = Jump;
                waterfall.TimeSlotCount = TimeSlotCount;
                waterfall.DelayDetermination = DelayDetermination;
                waterfall.StartSmoothing = StartSmoothing;
                waterfall.EndSmoothing = EndSmoothing;
                waterfall.StartColor = StartColor;
                waterfall.EndColor = EndColor;
                waterfall.Linearize = Linearize;
            }
            base.InvalidateSettings(redraw);
        }

        /// <inheritdoc/>
        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo) {
            if (Renderer is WaterfallRenderer oldRenderer) {
                float[] impulse = oldRenderer.Impulse;
                int sampleRate = oldRenderer.SampleRate;
                base.OnRenderSizeChanged(sizeInfo);
                if (impulse != null) {
                    SetImpulseResponse(impulse, sampleRate);
                } else {
                    InvalidateImage();
                }
            }
            else {
                base.OnRenderSizeChanged(sizeInfo);
            }
        }
    }
}
