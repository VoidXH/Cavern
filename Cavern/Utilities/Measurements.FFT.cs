using System;
using System.Numerics;
using System.Runtime.CompilerServices;

using Cavern.Utilities.Exceptions;

namespace Cavern.Utilities {
    public static partial class Measurements {
        /// <summary>
        /// FFT processor selector.
        /// </summary>
        static void ProcessFFT(Complex[] samples, FFTCache cache) {
            SmallFFTCacheException.ThrowIfTooSmall(cache.Size, samples.Length);

            if (samples.Length > 8) {
                if (CavernAmp.IsMono()) {
                    ProcessFFT_Mono(samples, cache, QMath.Log2(samples.Length) - 1);
                } else {
                    ProcessFFT(samples, cache, QMath.Log2(samples.Length) - 1);
                }
            } else {
                ProcessFFTSmall(samples);
            }
        }

        /// <summary>
        /// Outputs IFFT(X) * N.
        /// </summary>
        static void ProcessIFFT(Complex[] samples, FFTCache cache) {
            SmallFFTCacheException.ThrowIfTooSmall(cache.Size, samples.Length);

            samples.Conjugate();
            ProcessFFT(samples, cache);
            samples.Conjugate();
        }

        /// <summary>
        /// Actual FFT processing, somewhat in-place.
        /// </summary>
        static unsafe void ProcessFFT(Complex[] samples, FFTCache cache, int depth) {
            Complex[] even = cache.Even[depth],
                odd = cache.Odd[depth];
            int length = 1 << (depth + 1),
                sampleOffset = samples.Length == length + 2 ? 1 : 0;
            fixed (Complex* pSamplesBase = samples)
            fixed (Complex* pEven = even)
            fixed (Complex* pOddBase = odd) {
                Complex* pSamples = pSamplesBase + sampleOffset,
                    pOdd = pOddBase + 1,
                    result = pSamples,
                    end = result + length,
                    evenRef = pEven,
                    oddRef = pOdd;
                while (result != end) {
                    *evenRef++ = *result++;
                    *oddRef++ = *result++;
                }

                if (even.Length != 8) {
                    int lowerDepth = depth - 1;
                    ProcessFFT(even, cache, lowerDepth);
                    ProcessFFT(odd, cache, lowerDepth);
                } else {
                    ProcessFFT8(pEven);
                    ProcessFFT8(pOdd);
                }
            }

            fixed (Complex* pSamplesBase = samples)
            fixed (Complex* pEven = even)
            fixed (Complex* pOddBase = odd)
            fixed (float* pCosCache = FFTCache.cos[depth])
            fixed (float* pSinCache = FFTCache.sin[depth]) {
                int step = Vector<float>.Count >> 1;
                Vector2* result = (Vector2*)(pSamplesBase + sampleOffset),
                    mirror = result + (length >> 1),
                    end = mirror,
                    endSimd = end - step,
                    evenRef = (Vector2*)pEven,
                    oddRef = (Vector2*)(pOddBase + 1);
                float* cosCache = pCosCache,
                    sinCache = pSinCache;

                // SIMD pass
                while (result <= endSimd) {
                    Vector<float> oddRight = new Vector<float>(new Span<float>((float*)oddRef - 1, Vector<float>.Count)),
                        oddVec = new Vector<float>(new Span<float>((float*)oddRef, Vector<float>.Count)),
                        oddLeft = new Vector<float>(new Span<float>((float*)oddRef + 1, Vector<float>.Count));

                    Vector<float> newOdd =
                    // At even offsets: real * cos - imag * sin
                        (oddVec * new Vector<float>(new Span<float>(cosCache, Vector<float>.Count)) -
                        oddLeft * new Vector<float>(new Span<float>(sinCache, Vector<float>.Count))) * FFTCache.evenMask
                    // At odd offsets: real * sin + imag * cos
                        + (oddRight * new Vector<float>(new Span<float>(sinCache, Vector<float>.Count)) +
                        oddVec * new Vector<float>(new Span<float>(cosCache, Vector<float>.Count))) * FFTCache.oddMask;

                    Vector<float> evenSource = new Vector<float>(new Span<float>((float*)evenRef, Vector<float>.Count));
                    *(Vector<float>*)result = evenSource + newOdd;
                    *(Vector<float>*)mirror = evenSource - newOdd;

                    result += step;
                    mirror += step;
                    evenRef += step;
                    oddRef += step;
                    cosCache += Vector<float>.Count;
                    sinCache += Vector<float>.Count;
                }

                // Slow pass
                while (result != end) {
                    float oddRealSource = oddRef->X,
                        oddImagSource = oddRef->Y,
                        cachedCos = *cosCache,
                        cachedSin = *sinCache;
                    Vector2 newOdd = new Vector2(oddRealSource * cachedCos - oddImagSource * cachedSin,
                        oddRealSource * cachedSin + oddImagSource * cachedCos);

                    *result = *evenRef + newOdd;
                    *mirror = *evenRef - newOdd;

                    result++;
                    mirror++;
                    evenRef++;
                    oddRef++;
                    cosCache += 2;
                    sinCache += 2;
                }
            }
        }

        /// <summary>
        /// Actual FFT processing without SIMD as Mono has no support for it, somewhat in-place.
        /// </summary>
        static unsafe void ProcessFFT_Mono(Complex[] samples, FFTCache cache, int depth) {
            Complex[] even = cache.Even[depth],
                odd = cache.Odd[depth];
            int length = 1 << (depth + 1),
                sampleOffset = samples.Length == length + 2 ? 1 : 0;
            fixed (Complex* pSamplesBase = samples)
            fixed (Complex* pEven = even)
            fixed (Complex* pOddBase = odd) {
                Complex* pSamples = pSamplesBase + sampleOffset,
                    pOdd = pOddBase + 1,
                    result = pSamples,
                    end = result + length,
                    evenRef = pEven,
                    oddRef = pOdd;
                while (result != end) {
                    *evenRef++ = *result++;
                    *oddRef++ = *result++;
                }

                if (even.Length != 8) {
                    int lowerDepth = depth - 1;
                    ProcessFFT_Mono(even, cache, lowerDepth);
                    ProcessFFT_Mono(odd, cache, lowerDepth);
                } else {
                    ProcessFFT8(pEven);
                    ProcessFFT8(pOdd);
                }
            }

            fixed (Complex* pSamplesBase = samples)
            fixed (Complex* pEven = even)
            fixed (Complex* pOddBase = odd)
            fixed (float* pCosCache = FFTCache.cos[depth])
            fixed (float* pSinCache = FFTCache.sin[depth]) {
                Complex* result = pSamplesBase + sampleOffset,
                    mirror = result + (length >> 1),
                    end = mirror,
                    evenRef = pEven,
                    oddRef = pOddBase + 1;
                float* cosCache = pCosCache,
                    sinCache = pSinCache;

                // Slow pass
                while (result != end) {
                    float evenReal = evenRef->Real,
                        evenImag = evenRef->Imaginary,
                        oddRealSource = oddRef->Real,
                        oddImagSource = oddRef->Imaginary,
                        cachedCos = *cosCache,
                        cachedSin = *sinCache,
                        oddReal = oddRealSource * cachedCos - oddImagSource * cachedSin,
                        oddImag = oddRealSource * cachedSin + oddImagSource * cachedCos;

                    result->Real = evenReal + oddReal;
                    result->Imaginary = evenImag + oddImag;
                    mirror->Real = evenReal - oddReal;
                    mirror->Imaginary = evenImag - oddImag;

                    result++;
                    mirror++;
                    evenRef++;
                    oddRef++;
                    cosCache += 2;
                    sinCache += 2;
                }
            }
        }

        /// <summary>
        /// Perform 4 sample FFTs in a hardcoded, most efficient way.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static unsafe void ProcessFFT4(Complex* samples) {
            Vector2 evenValue = *(Vector2*)samples,
                oddValue = *(Vector2*)(samples + 2),
                evenValue1 = evenValue + oddValue,
                evenValue2 = evenValue - oddValue;

            evenValue = *(Vector2*)(samples + 1);
            oddValue = *(Vector2*)(samples + 3);
            Vector2 oddValue1 = evenValue + oddValue;
            oddValue = evenValue - oddValue;
            oddValue = new Vector2(oddValue.Y, -oddValue.X);

            *(Vector2*)samples = evenValue1 + oddValue1;
            *(Vector2*)(samples + 1) = evenValue2 + oddValue;
            *(Vector2*)(samples + 2) = evenValue1 - oddValue1;
            *(Vector2*)(samples + 3) = evenValue2 - oddValue;
        }


        /// <summary>
        /// Perform 8 sample FFTs in a hardcoded, most efficient way.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static unsafe void ProcessFFT8(Complex* samples) {
            Vector2 evenValue = *(Vector2*)samples,
                oddValue = *(Vector2*)(samples + 4),
                evenValue1 = evenValue + oddValue,
                evenValue2 = evenValue - oddValue;

            evenValue = *(Vector2*)(samples + 2);
            oddValue = *(Vector2*)(samples + 6);
            Vector2 oddValue1 = evenValue + oddValue;
            oddValue = evenValue - oddValue;
            oddValue = new Vector2(oddValue.Y, -oddValue.X);

            Vector2 even1 = evenValue1 + oddValue1;
            Vector2 even2 = evenValue2 + oddValue;
            Vector2 even3 = evenValue1 - oddValue1;
            Vector2 even4 = evenValue2 - oddValue;

            evenValue = *(Vector2*)(samples + 1);
            oddValue = *(Vector2*)(samples + 5);
            evenValue1 = evenValue + oddValue;
            evenValue2 = evenValue - oddValue;

            evenValue = *(Vector2*)(samples + 3);
            oddValue = *(Vector2*)(samples + 7);
            oddValue1 = evenValue + oddValue;
            oddValue = evenValue - oddValue;
            oddValue = new Vector2(oddValue.Y, -oddValue.X);

            Vector2 odd1 = evenValue1 + oddValue1;
            Vector2 odd2 = evenValue2 + oddValue;
            evenValue1 -= oddValue1; // odd3 from now
            evenValue2 -= oddValue; // odd4 from now

            const float sin = -0.70710678118f; // sin(-pi/4)
            odd2 = new Vector2(-odd2.X - odd2.Y, odd2.X - odd2.Y) * sin;
            evenValue1 = new Vector2(evenValue1.Y, -evenValue1.X);
            evenValue2 = new Vector2(evenValue2.X - evenValue2.Y, evenValue2.X + evenValue2.Y) * sin;

            *(Vector2*)samples = even1 + odd1;
            *(Vector2*)(samples + 1) = even2 + odd2;
            *(Vector2*)(samples + 2) = even3 + evenValue1;
            *(Vector2*)(samples + 3) = even4 + evenValue2;
            *(Vector2*)(samples + 4) = even1 - odd1;
            *(Vector2*)(samples + 5) = even2 - odd2;
            *(Vector2*)(samples + 6) = even3 - evenValue1;
            *(Vector2*)(samples + 7) = even4 - evenValue2;
        }

        /// <summary>
        /// Perform very small-size FFTs in a hardcoded, most efficient way.
        /// </summary>
        static unsafe void ProcessFFTSmall(Complex[] samples) {
            fixed (Complex* pSamples = samples) {
                if (samples.Length == 8) {
                    ProcessFFT8(pSamples);
                } else if (samples.Length == 4) {
                    ProcessFFT4(pSamples);
                } else if (samples.Length == 2) {
                    Vector2 evenValue = *(Vector2*)pSamples,
                        oddValue = *(Vector2*)(pSamples + 1);
                    *(Vector2*)pSamples = evenValue + oddValue;
                    *(Vector2*)(pSamples + 1) = evenValue - oddValue;
                }
            }
        }

        /// <summary>
        /// Fourier-transform a signal in 1D. The result is the spectral power.
        /// </summary>
        static unsafe void ProcessFFT(float[] samples, FFTCache cache) {
            int depth = QMath.Log2(samples.Length) - 1;
            if (samples.Length == 1) {
                return;
            }
            Complex[] even = cache.Even[depth], odd = cache.Odd[depth];
            for (int sample = 0, pair = 0; pair < samples.Length; sample++, pair += 2) {
                even[sample] = new Complex(samples[pair]);
                odd[sample + 1] = new Complex(samples[pair + 1]);
            }

            if (even.Length == 8) {
                fixed (Complex* pEven = even)
                fixed (Complex* pOddBase = odd) {
                    ProcessFFT8(pEven);
                    ProcessFFT8(pOddBase + 1);
                }
            } else if (CavernAmp.IsMono()) {
                ProcessFFT_Mono(even, cache, depth - 1);
                ProcessFFT_Mono(odd, cache, depth - 1);
            } else {
                ProcessFFT(even, cache, depth - 1);
                ProcessFFT(odd, cache, depth - 1);
            }

            float[] cosCache = FFTCache.cos[depth],
                sinCache = FFTCache.sin[depth];
            int halfLength = samples.Length >> 1;
            for (int i = 0; i < halfLength; i++) {
                Complex oddValue = odd[i + 1];
                float
                    cosRef = cosCache[i << 1],
                    sinRef = sinCache[i << 1],
                    oddReal = oddValue.Real * cosRef - oddValue.Imaginary * sinRef,
                    oddImag = oddValue.Real * sinRef + oddValue.Imaginary * cosRef,
                    real = even[i].Real + oddReal,
                    imaginary = even[i].Imaginary + oddImag;
                samples[i] = MathF.Sqrt(real * real + imaginary * imaginary);
                real = even[i].Real - oddReal;
                imaginary = even[i].Imaginary - oddImag;
                samples[i + halfLength] = MathF.Sqrt(real * real + imaginary * imaginary);
            }
        }
    }
}
