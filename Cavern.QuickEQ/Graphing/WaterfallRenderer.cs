using System;
using System.Collections.Generic;

using Cavern.QuickEQ.Equalization;
using Cavern.QuickEQ.Measurement;
using Cavern.Utilities;

namespace Cavern.QuickEQ.Graphing {
    /// <summary>
    /// Displays an impulse response as a waterfall of windowed time slots.
    /// </summary>
    public class WaterfallRenderer : GraphRenderer {
        /// <summary>
        /// Measurement type of this renderer.
        /// </summary>
        public override DrawableMeasurementType Type => DrawableMeasurementType.Waveform;

        /// <summary>
        /// Total number of samples per time slot.
        /// </summary>
        public int WindowLength {
            get => windowLength;
            set {
                if (windowLength != value) {
                    windowLength = value;
                    ReRenderFull();
                }
            }
        }
        int windowLength = 16384;

        /// <summary>
        /// How many windowed samples are processed before the temporal center.
        /// </summary>
        public int LeftWindowLength {
            get => leftWindowLength;
            set {
                if (leftWindowLength != value) {
                    leftWindowLength = value;
                    ReRenderFull();
                }
            }
        }
        int leftWindowLength = 25;

        /// <summary>
        /// Windowing function applied at the start of every time slot.
        /// </summary>
        public Window LeftWindowFunction {
            get => leftWindowFunction;
            set {
                if (leftWindowFunction != value) {
                    leftWindowFunction = value;
                    ReRenderFull();
                }
            }
        }
        Window leftWindowFunction = Window.Tukey;

        /// <summary>
        /// Windowing function applied at the end of every time slot.
        /// </summary>
        public Window RightWindowFunction {
            get => rightWindowFunction;
            set {
                if (rightWindowFunction != value) {
                    rightWindowFunction = value;
                    ReRenderFull();
                }
            }
        }
        Window rightWindowFunction = Window.Tukey;

        /// <summary>
        /// Difference between waterfall time slots in samples.
        /// </summary>
        public int Jump {
            get => jump;
            set {
                if (jump != value) {
                    jump = value;
                    ReRenderFull();
                }
            }
        }
        int jump = Listener.DefaultSampleRate / 100;

        /// <summary>
        /// Total number of time slots displayed.
        /// </summary>
        public int TimeSlotCount {
            get => timeSlotCount;
            set {
                if (timeSlotCount != value) {
                    timeSlotCount = value;
                    ReRenderFull();
                }
            }
        }
        int timeSlotCount = 30;

        /// <summary>
        /// Method used to determine the delay (peak) position of the impulse response.
        /// </summary>
        public DelayDeterminationType DelayDetermination {
            get => delayDetermination;
            set {
                if (delayDetermination != value) {
                    delayDetermination = value;
                    ReRenderFull();
                }
            }
        }
        DelayDeterminationType delayDetermination = DelayDeterminationType.ImpulsePeak;

        /// <summary>
        /// Smoothing window width in octaves at the beginning of each frequency response.
        /// </summary>
        public double StartSmoothing {
            get => startSmoothing;
            set {
                double smoothing = Math.Max(0, value);
                if (startSmoothing != smoothing) {
                    startSmoothing = smoothing;
                    ReRenderFull();
                }
            }
        }
        double startSmoothing = 1 / 12.0;

        /// <summary>
        /// Smoothing window width in octaves at the end of each frequency response.
        /// </summary>
        public double EndSmoothing {
            get => endSmoothing;
            set {
                double smoothing = Math.Max(0, value);
                if (endSmoothing != smoothing) {
                    endSmoothing = smoothing;
                    ReRenderFull();
                }
            }
        }
        double endSmoothing = 1 / 3.0;

        /// <summary>
        /// ARGB color drawn at the first time slot.
        /// </summary>
        public uint StartColor {
            get => startColor;
            set {
                if (startColor != value) {
                    startColor = value;
                    ReRenderFull();
                }
            }
        }
        uint startColor = 0xFF0000FF;

        /// <summary>
        /// ARGB color drawn at the last time slot.
        /// </summary>
        public uint EndColor {
            get => endColor;
            set {
                if (endColor != value) {
                    endColor = value;
                    ReRenderFull();
                }
            }
        }
        uint endColor = 0xFFFF0000;

        /// <summary>
        /// Sample rate in Hz of the impulse response.
        /// </summary>
        public int SampleRate {
            get => sampleRate;
            set {
                int rate = Math.Max(1, value);
                if (sampleRate != rate) {
                    sampleRate = rate;
                    ReRenderFull();
                }
            }
        }
        int sampleRate = Listener.DefaultSampleRate;

        /// <summary>
        /// Impulse response being displayed.
        /// </summary>
        public float[] Impulse {
            get => impulse;
            private set {
                if (impulse != value) {
                    impulse = value;
                    ReRenderFull();
                }
            }
        }
        float[] impulse;

        /// <summary>
        /// Set all curves relative to the first one.
        /// </summary>
        public bool Linearize {
            get => linearize;
            set {
                if (linearize != value) {
                    linearize = value;
                    ReRenderFull();
                }
            }
        }
        bool linearize;

        /// <summary>
        /// Draws a waterfall graph of an impulse response.
        /// </summary>
        public WaterfallRenderer(int width, int height) : base(width, height) {
            Logarithmic = true;
            StartFrequency = 20;
            Extend = false;
            EndFrequency = 20000;
        }

        /// <summary>
        /// Sets the impulse response to be displayed.
        /// </summary>
        /// <param name="impulse">Impulse response in linear samples.</param>
        /// <param name="sampleRate">Sample rate in Hz of the impulse response.</param>
        public void SetImpulseResponse(float[] impulse, int sampleRate) {
            SampleRate = sampleRate;
            Jump = Math.Max(1, (int)Math.Round(sampleRate / 1000.0));
            SetImpulseResponse(impulse, true);
        }

        /// <inheritdoc/>
        public override void Clear() {
            impulse = null;
            base.Clear();
        }

        /// <summary>
        /// Sets the stored impulse response and, if <paramref name="redraw"/>, re-renders the graph.
        /// </summary>
        /// <param name="impulse">Impulse response in linear samples.</param>
        /// <param name="redraw">Re-render the graph when the stored impulse response changes.</param>
        internal void SetImpulseResponse(float[] impulse, bool redraw) {
            if (impulse == null) {
                return;
            }
            this.impulse = (float[])impulse.Clone();
            if (redraw) {
                ReRenderFull();
            }
        }

        /// <inheritdoc/>
        protected override void ReRenderFull() {
            if (impulse == null) {
                base.Clear();
                return;
            }

            int slotCount = Math.Max(timeSlotCount, 1);
            int windowLen = Math.Clamp(windowLength, 1, impulse.Length);
            int leftLength = Math.Clamp(leftWindowLength, 1, windowLen);
            int jumpLen = Math.Max(jump, 1);
            int rate = sampleRate;
            int fftSize = NextPowerOfTwo(windowLen);
            int peakIndex = (int)MathF.Round(DelayCalculation.Get(impulse, delayDetermination));
            int firstStart = peakIndex - leftLength;

            using FFTCachePool pool = new FFTCachePool(fftSize);
            float[][] slotResponses = new float[slotCount][];
            for (int slot = 0; slot < slotCount; slot++) {
                int slotStart = firstStart + slot * jumpLen;
                float[] response = BuildSlotResponse(slotStart, pool);
                slotResponses[slot] = response;
            }

            float freqStep = (float)rate / fftSize;
            int half = fftSize / 2;
            Equalizer[] timeSlots = new Equalizer[slotCount];
            for (int slot = 0; slot < slotCount; slot++) {
                float[] response = slotResponses[slot];
                List<Band> bands = new List<Band>(half + 1);
                for (int i = 0; i <= half; i++) {
                    bands.Add(new Band(freqStep * i, response[i]));
                }
                Equalizer curve = new Equalizer(bands, true);
                if (startSmoothing != 0 || endSmoothing != 0) {
                    curve.Smooth(startSmoothing, endSmoothing);
                }
                timeSlots[slot] = curve;
            }

            if (linearize) {
                LinearizeCurves(timeSlots);
            } else {
                Peak = GetVisiblePeakGain(timeSlots[0]);
            }

            base.Clear();
            for (int slot = 0; slot < slotCount; slot++) {
                AddCurve(timeSlots[slot], GetSlotColor(slot, slotCount), false);
            }
            base.ReRenderFull();
        }

        /// <summary>
        /// Make all time slots relative to the first.
        /// </summary>
        void LinearizeCurves(Equalizer[] timeSlots) {
            for (int i = timeSlots.Length - 1; i >= 0; i--) {
                timeSlots[i].AlignTo(timeSlots[0]);
            }
            Peak = 0;
        }

        /// <summary>
        /// Gets the highest gain in <paramref name="curve"/> within the visible frequency range.
        /// </summary>
        float GetVisiblePeakGain(Equalizer curve) {
            double peak = double.NegativeInfinity;
            for (int i = 0, c = curve.Bands.Count; i < c; i++) {
                Band band = curve.Bands[i];
                if (band.Frequency >= StartFrequency && band.Frequency <= EndFrequency && peak < band.Gain) {
                    peak = band.Gain;
                }
            }
            peak = Math.Max(peak, curve[StartFrequency]);
            peak = Math.Max(peak, curve[EndFrequency]);
            return (float)peak;
        }

        /// <summary>
        /// Gets the windowed samples of the time slot starting at <paramref name="slotStart"/>.
        /// </summary>
        /// <param name="slotStart">Sample index in the stored impulse where the slot begins.</param>
        float[] BuildWindowed(int slotStart) {
            int length = Math.Clamp(windowLength, 1, impulse.Length);
            int leftLength = Math.Clamp(leftWindowLength, 1, length);
            float[] windowed = new float[length];
            for (int sample = 0, c = length; sample < c; sample++) {
                int sourceIndex = slotStart + sample;
                windowed[sample] = (sourceIndex >= 0 && sourceIndex < impulse.Length) ? impulse[sourceIndex] : 0f;
            }
            Windowing.ApplyWindow(windowed, leftWindowFunction, rightWindowFunction, 0, leftLength, length);
            return windowed;
        }

        /// <summary>
        /// Gets the FFT frequency response of the time slot starting at <paramref name="slotStart"/>, in dB from 0 Hz to the Nyquist frequency.
        /// </summary>
        float[] BuildSlotResponse(int slotStart, FFTCachePool pool) {
            float[] windowed = BuildWindowed(slotStart);
            int fftSize = NextPowerOfTwo(windowed.Length);
            float[] data = new float[fftSize];
            Array.Copy(windowed, data, windowed.Length);
            FFTCache cache = pool.Lease();
            Measurements.InPlaceFFT(data, cache);
            pool.Return(cache);
            int binCount = (fftSize >> 1) + 1;
            float[] response = new float[binCount];
            for (int bin = 0; bin < binCount; bin++) {
                response[bin] = 20 * MathF.Log10(MathF.Max(data[bin], float.Epsilon));
            }
            return response;
        }

        /// <summary>
        /// Gets the smallest power of two greater than or equal to <paramref name="value"/>, with a floor of 16 since the FFT's in-place path requires at least 16 samples
        /// to reach its 8-point base case.
        /// </summary>
        /// <param name="value">The value to round up, in samples.</param>
        int NextPowerOfTwo(int value) {
            int power = 16;
            while (power < value) {
                power <<= 1;
            }
            return power;
        }

        /// <summary>
        /// Gets the ARGB color of a time slot as a linear fade between <see cref="StartColor"/> and <see cref="EndColor"/>.
        /// </summary>
        /// <param name="slot">Index of the time slot (0-based).</param>
        /// <param name="slotCount">Total number of time slots.</param>
        uint GetSlotColor(int slot, int slotCount) {
            float t = slotCount > 1 ? (float)slot / (slotCount - 1) : 0f;
            int a = (int)QMath.Lerp((startColor >> 24) & 0xFF, (endColor >> 24) & 0xFF, t);
            int r = (int)QMath.Lerp((startColor >> 16) & 0xFF, (endColor >> 16) & 0xFF, t);
            int g = (int)QMath.Lerp((startColor >> 8) & 0xFF, (endColor >> 8) & 0xFF, t);
            int b = (int)QMath.Lerp(startColor & 0xFF, endColor & 0xFF, t);
            return (uint)((a & 0xFF) << 24) | (uint)((r & 0xFF) << 16) | (uint)((g & 0xFF) << 8) | (uint)(b & 0xFF);
        }
    }
}
