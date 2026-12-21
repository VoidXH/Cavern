using System;
using System.Runtime.CompilerServices;

using Cavern.Filters;
using Cavern.QuickEQ.Utilities;
using Cavern.Utilities;
using Cavern.Utilities.Threading;
using Cavern.Waveforms;

namespace Cavern.QuickEQ.Measurement {
    /// <summary>
    /// Methods for calculating delays of signals, be it in impulse response or transfer function format.
    /// </summary>
    public static class DelayCalculation {
        /// <summary>
        /// The fixed highpass frequency in Hz that <see cref="DelayDeterminationType.ImpulsePeakBandpassed"/> applies before peak detection.
        /// </summary>
        public static double ImpulsePeakBandpassHighpass { get; set; } = 40;

        /// <summary>
        /// The fixed lowpass frequency in Hz that <see cref="DelayDeterminationType.ImpulsePeakBandpassed"/> applies before peak detection.
        /// </summary>
        public static double ImpulsePeakBandpassLowpass { get; set; } = 120;

        /// <summary>
        /// Get the delay of an <paramref name="impulseResponse"/> by a determined <paramref name="method"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Get(float[] impulseResponse, DelayDeterminationType method) => method == DelayDeterminationType.ImpulsePeakBandpassed
            ? GetImpulsePeakBandpassedDelay(impulseResponse, Listener.DefaultSampleRate)
            : Get(impulseResponse, method, 1, 2);

        /// <summary>
        /// Get the delay of an <paramref name="impulseResponse"/> by a determined <paramref name="method"/>. Better performance is achieved with an <see cref="FFTCache"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Get(float[] impulseResponse, DelayDeterminationType method, FFTCache cache) => method == DelayDeterminationType.ImpulsePeakBandpassed
            ? GetImpulsePeakBandpassedDelay(impulseResponse, Listener.DefaultSampleRate)
            : Get(impulseResponse, method, cache, 1, 2);

        /// <summary>
        /// Get the delay of an <paramref name="impulseResponse"/> by a determined <paramref name="method"/> with explicit frequency range parameters.
        /// </summary>
        public static float Get(float[] impulseResponse, DelayDeterminationType method, int endFreq, int sampleRate) {
            using FFTCache cache = new FFTCache(impulseResponse.Length);
            return Get(impulseResponse, method, cache, endFreq, sampleRate);
        }

        /// <summary>
        /// Get the delay of an <paramref name="impulseResponse"/> by a determined <paramref name="method"/> with explicit frequency range parameters.
        /// Better performance is achieved with an <see cref="FFTCache"/>.
        /// </summary>
        public static float Get(float[] impulseResponse, DelayDeterminationType method, FFTCache cache, int endFreq, int sampleRate) => method switch {
            DelayDeterminationType.None => 0,
            DelayDeterminationType.Slope => GetSlopeDelay(impulseResponse.FFT(cache), endFreq, sampleRate),
            DelayDeterminationType.SlopeWindowed => GetSlopeWindowedDelay(impulseResponse),
            DelayDeterminationType.ImpulsePeak => GetImpulsePeakDelay(impulseResponse),
            DelayDeterminationType.ImpulseEnvelopePeak => GetImpulseEnvelopePeakDelay(impulseResponse),
            DelayDeterminationType.ImpulsePeakBandpassed => GetImpulsePeakBandpassedDelay(impulseResponse, sampleRate),
            _ => throw new NotImplementedException(),
        };

        /// <summary>
        /// Get the delay of a <paramref name="transferFunction"/> by a determined <paramref name="method"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Get(Complex[] transferFunction, DelayDeterminationType method) => method == DelayDeterminationType.ImpulsePeakBandpassed
            ? GetImpulsePeakBandpassedDelay(transferFunction, Listener.DefaultSampleRate)
            : Get(transferFunction, method, 1, 2);

        /// <summary>
        /// Get the delay of a <paramref name="transferFunction"/> by a determined <paramref name="method"/>. Better performance is achieved with an <see cref="FFTCache"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Get(Complex[] transferFunction, DelayDeterminationType method, FFTCache cache) => method == DelayDeterminationType.ImpulsePeakBandpassed
            ? GetImpulsePeakBandpassedDelay(transferFunction, cache, Listener.DefaultSampleRate)
            : Get(transferFunction, method, cache, 1, 2);

        /// <summary>
        /// Get the delay of a <paramref name="transferFunction"/> by a determined <paramref name="method"/> with explicit frequency range parameters.
        /// </summary>
        public static float Get(Complex[] transferFunction, DelayDeterminationType method, int endFreq, int sampleRate) {
            using FFTCache cache = new FFTCache(transferFunction.Length);
            return Get(transferFunction, method, cache, endFreq, sampleRate);
        }

        /// <summary>
        /// Get the delay of a <paramref name="transferFunction"/> by a determined <paramref name="method"/> with explicit frequency range parameters.
        /// Better performance is achieved with an <see cref="FFTCache"/>.
        /// </summary>
        public static float Get(Complex[] transferFunction, DelayDeterminationType method, FFTCache cache, int endFreq, int sampleRate) => method switch {
            DelayDeterminationType.None => 0,
            DelayDeterminationType.Slope => GetSlopeDelay(transferFunction, endFreq, sampleRate),
            DelayDeterminationType.SlopeWindowed => GetSlopeWindowedDelay(transferFunction, cache),
            DelayDeterminationType.ImpulsePeak => GetImpulsePeakDelay(transferFunction, cache),
            DelayDeterminationType.ImpulseEnvelopePeak => GetImpulseEnvelopePeakDelay(transferFunction, cache),
            DelayDeterminationType.ImpulsePeakBandpassed => GetImpulsePeakBandpassedDelay(transferFunction, cache, sampleRate),
            _ => throw new NotImplementedException(),
        };

        /// <summary>
        /// Get the delay of each channel of a <paramref name="multichannel"/> impulse response by a determined <paramref name="method"/>.
        /// </summary>
        public static float[] Get(MultichannelWaveform multichannel, DelayDeterminationType method, FFTCachePool pool, bool multithreaded) =>
            Get(multichannel, method, pool, multithreaded, Listener.DefaultSampleRate);

        /// <summary>
        /// Get the delay of each channel of a <paramref name="multichannel"/> impulse response by a determined <paramref name="method"/>,
        /// using an explicit <paramref name="sampleRate"/> for methods that depend on it, like <see cref="DelayDeterminationType.ImpulsePeakBandpassed"/>.
        /// </summary>
        public static float[] Get(MultichannelWaveform multichannel, DelayDeterminationType method, FFTCachePool pool, bool multithreaded, int sampleRate) {
            float[] result = new float[multichannel.Channels];
            Parallelizer.ForUnchecked(0, multichannel.Channels, i => {
                FFTCache cache = pool.Lease();
                result[i] = method == DelayDeterminationType.ImpulsePeakBandpassed
                    ? GetImpulsePeakBandpassedDelay(multichannel[i], sampleRate)
                    : Get(multichannel[i], method, cache);
                pool.Return(cache);
            }, multithreaded);
            return result;
        }

        /// <summary>
        /// Get the delay of each channel of a <paramref name="multichannel"/> transfer function by a determined <paramref name="method"/>.
        /// </summary>
        public static float[] Get(MultichannelTransferFunction multichannel, DelayDeterminationType method, FFTCachePool pool, bool multithreaded) =>
            Get(multichannel, method, pool, multithreaded, Listener.DefaultSampleRate);

        /// <summary>
        /// Get the delay of each channel of a <paramref name="multichannel"/> transfer function by a determined <paramref name="method"/>,
        /// using an explicit <paramref name="sampleRate"/> for methods that depend on it, like <see cref="DelayDeterminationType.ImpulsePeakBandpassed"/>.
        /// </summary>
        public static float[] Get(MultichannelTransferFunction multichannel, DelayDeterminationType method, FFTCachePool pool, bool multithreaded, int sampleRate) {
            float[] result = new float[multichannel.Channels];
            Parallelizer.ForUnchecked(0, multichannel.Channels, i => {
                FFTCache cache = pool.Lease();
                result[i] = method == DelayDeterminationType.ImpulsePeakBandpassed
                    ? GetImpulsePeakBandpassedDelay(multichannel[i], cache, sampleRate)
                    : Get(multichannel[i], method, cache);
                pool.Return(cache);
            }, multithreaded);
            return result;
        }

        /// <summary>
        /// Get the delay of an <paramref name="impulseResponse"/> by the slope of the phase response.
        /// </summary>
        public static float GetSlopeDelay(float[] impulseResponse) => GetSlopeDelay(impulseResponse.FFT());

        /// <summary>
        /// Get the delay of an <paramref name="impulseResponse"/> by the slope of the phase response.
        /// </summary>
        public static float GetSlopeDelay(float[] impulseResponse, FFTCache cache) => GetSlopeDelay(impulseResponse.FFT(cache));

        /// <summary>
        /// Get the delay of an <paramref name="impulseResponse"/> by the slope of the phase response after the phase is windowed to the envelope peak's +/-64 sample area.
        /// This is practically the same result as <see cref="DelayDeterminationType.ImpulseEnvelopePeak"/>, but with subsample precision.
        /// </summary>
        public static float GetSlopeWindowedDelay(float[] impulseResponse) {
            int delay = GetImpulseEnvelopePeakDelay(impulseResponse);
            float[] windowed = impulseResponse.FastClone();
            Windowing.ApplyWindow(windowed, Window.Tukey, Window.Tukey, delay - 64, delay, delay + 64);
            return GetSlopeDelay(windowed);
        }

        /// <summary>
        /// Get the delay of an <paramref name="impulseResponse"/> by the highest absolute value sample.
        /// </summary>
        public static int GetImpulsePeakDelay(float[] impulseResponse) => impulseResponse.GetPeakPosition();

        /// <summary>
        /// Get the delay of an <paramref name="impulseResponse"/> by the highest absolute value sample of the impulse response's envelope.
        /// </summary>
        public static int GetImpulseEnvelopePeakDelay(float[] impulseResponse) {
            float[] envelope = Measurements.GetEnvelope(impulseResponse);
            return GetImpulsePeakDelay(envelope);
        }

        /// <summary>
        /// Get the delay of an <paramref name="impulseResponse"/> by the highest absolute value sample after bandpassing it with a fixed
        /// <see cref="ImpulsePeakBandpassHighpass"/>-<see cref="ImpulsePeakBandpassLowpass"/> Hz bandpass filter with default settings, which makes the peak detection robust against high-frequency noise and ringing.
        /// </summary>
        public static int GetImpulsePeakBandpassedDelay(float[] impulseResponse, int sampleRate) {
            float[] bandpassed = impulseResponse.FastClone();
            new BandpassFlat(ImpulsePeakBandpassHighpass, ImpulsePeakBandpassLowpass, sampleRate).Process(bandpassed);
            return GetImpulsePeakDelay(bandpassed);
        }

        /// <summary>
        /// Get the delay of a <paramref name="transferFunction"/> by the slope of the phase response in samples.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float GetSlopeDelay(Complex[] transferFunction) => GetSlopeDelay(transferFunction, 1, 2); // Will result in full band check

        /// <summary>
        /// Get the delay of a <paramref name="transferFunction"/> by the slope of the phase response in samples.
        /// </summary>
        public static float GetSlopeDelay(Complex[] transferFunction, int endFreq, int sampleRate) {
            float[] result = Measurements.GetPhase(transferFunction);
            Measurements.UnwrapPhase(result);
            (double slope, double _) = GraphUtils.GetRegression(result, 0, QMath.FrequencyToBin(endFreq, sampleRate, (int)transferFunction.LongLength));
            double delaySamples = -slope * transferFunction.Length / (2 * Math.PI);
            return (float)(delaySamples < 0 ? transferFunction.Length + delaySamples : delaySamples);
        }

        /// <summary>
        /// Get the delay of  a <paramref name="transferFunction"/> by the slope of the phase response after the phase is windowed to the envelope peak's +/-64 sample area.
        /// This is practically the same result as <see cref="DelayDeterminationType.ImpulseEnvelopePeak"/>, but with subsample precision.
        /// </summary>
        public static float GetSlopeWindowedDelay(Complex[] transferFunction) {
            using FFTCache cache = new FFTCache(transferFunction.Length);
            return GetSlopeWindowedDelay(transferFunction, cache);
        }

        /// <summary>
        /// Get the delay of  a <paramref name="transferFunction"/> by the slope of the phase response after the phase is windowed to the envelope peak's +/-64 sample area.
        /// This is practically the same result as <see cref="DelayDeterminationType.ImpulseEnvelopePeak"/>, but with subsample precision.
        /// </summary>
        public static float GetSlopeWindowedDelay(Complex[] transferFunction, FFTCache cache) {
            int delay = GetImpulseEnvelopePeakDelay(transferFunction);
            float[] windowed = transferFunction.GetRealIFFT(cache);
            Windowing.ApplyWindow(windowed, Window.Tukey, Window.Tukey, delay - 64, delay, delay + 64);
            return GetSlopeDelay(windowed);
        }

        /// <summary>
        /// Get the delay of a <paramref name="transferFunction"/> by the highest absolute value sample of the impulse response.
        /// </summary>
        public static int GetImpulsePeakDelay(Complex[] transferFunction) => GetImpulsePeakDelay(transferFunction.GetRealIFFT());

        /// <summary>
        /// Get the delay of a <paramref name="transferFunction"/> by the highest absolute value sample of the impulse response.
        /// </summary>
        public static int GetImpulsePeakDelay(Complex[] transferFunction, FFTCache cache) => GetImpulsePeakDelay(transferFunction.GetRealIFFT(cache));

        /// <summary>
        /// Get the delay of a <paramref name="transferFunction"/> by the highest absolute value sample of the impulse response's envelope.
        /// </summary>
        public static int GetImpulseEnvelopePeakDelay(Complex[] transferFunction) {
            using FFTCache cache = new FFTCache(transferFunction.Length);
            return GetImpulseEnvelopePeakDelay(transferFunction, cache);
        }

        /// <summary>
        /// Get the delay of a <paramref name="transferFunction"/> by the highest absolute value sample of the impulse response's envelope.
        /// </summary>
        public static int GetImpulseEnvelopePeakDelay(Complex[] transferFunction, FFTCache cache) {
            float[] impulseResponse = transferFunction.GetRealIFFT(cache);
            return GetImpulseEnvelopePeakDelay(impulseResponse);
        }

        /// <summary>
        /// Get the delay of a <paramref name="transferFunction"/> by the highest absolute value sample of its impulse response after bandpassing it with a fixed
        /// <see cref="ImpulsePeakBandpassHighpass"/>-<see cref="ImpulsePeakBandpassLowpass"/> Hz bandpass filter with default settings, which makes the peak detection robust against high-frequency noise and ringing.
        /// </summary>
        public static int GetImpulsePeakBandpassedDelay(Complex[] transferFunction, int sampleRate) {
            using FFTCache cache = new FFTCache(transferFunction.Length);
            return GetImpulsePeakBandpassedDelay(transferFunction, cache, sampleRate);
        }

        /// <summary>
        /// Get the delay of a <paramref name="transferFunction"/> by the highest absolute value sample of its impulse response after bandpassing it with a fixed
        /// <see cref="ImpulsePeakBandpassHighpass"/>-<see cref="ImpulsePeakBandpassLowpass"/> Hz bandpass filter with default settings, which makes the peak detection robust against high-frequency noise and ringing.
        /// </summary>
        public static int GetImpulsePeakBandpassedDelay(Complex[] transferFunction, FFTCache cache, int sampleRate) =>
            GetImpulsePeakBandpassedDelay(transferFunction.GetRealIFFT(cache), sampleRate);
    }
}
