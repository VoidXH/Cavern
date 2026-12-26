using System;
using UnityEngine;

using Cavern.QuickEQ.SignalGeneration;
using Cavern.Utilities;

namespace Cavern.QuickEQ.Sweeping {
    /// <summary>
    /// The measurement sweep signal and its Fourier transforms, kept together for response calculation optimizations.
    /// </summary>
    internal class SweepSignal : IDisposable {
        /// <summary>
        /// The measurement signal samples in the time domain.
        /// </summary>
        public float[] Reference { get; }

        /// <summary>
        /// The Fourier transform of <see cref="Reference"/> for response calculation optimizations.
        /// </summary>
        public Complex[] FFT { get; }

        /// <summary>
        /// The Fourier transform of <see cref="Reference"/> with high frequencies removed for LFE noise suppression.
        /// </summary>
        public Complex[] FFTlow { get; }

        /// <summary>
        /// FFT constant cache for the sweep FFT size, shared with the response calculations.
        /// </summary>
        public FFTCache Cache { get; }

        /// <summary>
        /// Generates the sweep signal and its Fourier transforms.
        /// </summary>
        /// <param name="bypass">A tone to use instead of the generated sweep, or null to generate one.</param>
        /// <param name="startFreq">Frequency at the beginning of the sweep.</param>
        /// <param name="endFreq">Frequency at the end of the sweep.</param>
        /// <param name="endFreqLFE">Maximum checked frequency for LFE channels.</param>
        /// <param name="sweepGain">Measurement signal gain in decibels relative to full scale.</param>
        /// <param name="sweepLength">Length of the measurement signal. Must be a power of 2.</param>
        /// <param name="sampleRate">Measurement sample rate.</param>
        /// <param name="denoiseIRs">Whether to remove noise outside the sweep frequency range.</param>
        public SweepSignal(float[] bypass, float startFreq, float endFreq, float endFreqLFE, float sweepGain, int sweepLength, int sampleRate, bool denoiseIRs) {
            if (bypass == null) {
                Reference = SweepGenerator.Frame(SweepGenerator.Exponential(startFreq, endFreq, sweepLength, sampleRate));
            } else {
                Reference = bypass.FastClone();
            }
            WaveformUtils.Gain(Reference, Mathf.Pow(10, sweepGain / 20));
            Cache = new FFTCache(Reference.Length);
            FFT = Reference.FFT(Cache);
            FFTlow = FFT.FastClone();
            if (denoiseIRs) {
                Measurements.OffbandGain(FFT, startFreq, endFreq, sampleRate, 100);
                Measurements.OffbandGain(FFTlow, startFreq, endFreqLFE, sampleRate, 100);
            }
        }

        /// <summary>
        /// Frees the resources used by this object.
        /// </summary>
        public void Dispose() => Cache?.Dispose();
    }
}