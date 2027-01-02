using System;
using System.Runtime.InteropServices;

namespace Cavern.Utilities {
    // Native versions of the Convolution Box Format entry input/output functions.
    public static partial class CavernAmp {
        #region CBFEntry
        /// <summary>
        /// Read the next entry from a Convolution Box Format buffer.
        /// </summary>
        /// <param name="data">The buffer holding the serialized entries.</param>
        /// <param name="position">The byte offset, advanced past the entry that was read.</param>
        /// <returns>The native entry handle, or <see cref="IntPtr.Zero"/> on end of buffer or a malformed entry.</returns>
        public static unsafe IntPtr CBFEntry_Read(byte[] data, ref int position) {
            int offset = position;
            fixed (byte* pData = data) {
                IntPtr entry = CBFEntry_Read(pData, data.Length, &offset);
                position = offset;
                return entry;
            }
        }

        /// <summary>
        /// Get the type tag of an entry: 0 for a matrix entry, 1 for a convolution entry.
        /// </summary>
        /// <param name="entry">Native CBF entry handle</param>
        [DllImport("CavernAmp.dll")]
        public static extern int CBFEntry_GetType(IntPtr entry);

        /// <summary>
        /// Write an entry into a buffer.
        /// </summary>
        /// <param name="entry">The native entry handle to serialize.</param>
        /// <param name="buffer">The destination buffer.</param>
        /// <returns>The number of bytes written, or -1 if the buffer is too small.</returns>
        public static unsafe int CBFEntry_Write(IntPtr entry, byte[] buffer) {
            fixed (byte* pBuffer = buffer) {
                return CBFEntry_Write(entry, pBuffer, buffer.Length);
            }
        }

        /// <summary>
        /// Dispose a native CBF entry.
        /// </summary>
        /// <param name="entry">Native CBF entry handle</param>
        [DllImport("CavernAmp.dll")]
        public static extern void CBFEntry_Dispose(IntPtr entry);

        /// <summary>
        /// Read the next entry from a Convolution Box Format buffer.
        /// </summary>
        [DllImport("CavernAmp.dll")]
        static extern unsafe IntPtr CBFEntry_Read(byte* data, int length, int* position);

        /// <summary>
        /// Write an entry into a buffer.
        /// </summary>
        [DllImport("CavernAmp.dll")]
        static extern unsafe int CBFEntry_Write(IntPtr entry, byte* buffer, int bufferLength);
        #endregion

        #region MatrixEntry
        /// <summary>
        /// Create an empty native matrix entry.
        /// </summary>
        [DllImport("CavernAmp.dll")]
        public static extern IntPtr MatrixEntry_Create();

        /// <summary>
        /// Get the number of mixes in a native matrix entry.
        /// </summary>
        /// <param name="entry">Native matrix entry handle</param>
        [DllImport("CavernAmp.dll")]
        public static extern int MatrixEntry_GetMixCount(IntPtr entry);

        /// <summary>
        /// Get the source channel of a mix.
        /// </summary>
        /// <param name="entry">Native matrix entry handle</param>
        /// <param name="index">The mix index</param>
        [DllImport("CavernAmp.dll")]
        public static extern int MatrixEntry_GetMixSource(IntPtr entry, int index);

        /// <summary>
        /// Get the number of target channels of a mix.
        /// </summary>
        /// <param name="entry">Native matrix entry handle</param>
        /// <param name="index">The mix index</param>
        [DllImport("CavernAmp.dll")]
        public static extern int MatrixEntry_GetMixTargetCount(IntPtr entry, int index);

        /// <summary>
        /// Fill an array with the target channels of a mix.
        /// </summary>
        /// <param name="entry">Native matrix entry handle</param>
        /// <param name="index">The mix index</param>
        /// <param name="targets">Pre-allocated array, size = <see cref="MatrixEntry_GetMixTargetCount"/></param>
        public static unsafe void MatrixEntry_GetMixTargets(IntPtr entry, int index, int[] targets) {
            fixed (int* pTargets = targets) {
                MatrixEntry_GetMixTargets(entry, index, pTargets);
            }
        }

        /// <summary>
        /// Add mixes of many source channels all being mixed to the same target channels.
        /// </summary>
        /// <param name="entry">Native matrix entry handle</param>
        /// <param name="sources">The source channel indices</param>
        /// <param name="targets">The target channel indices</param>
        public static unsafe void MatrixEntry_Expand(IntPtr entry, int[] sources, int[] targets) {
            fixed (int* pSources = sources)
            fixed (int* pTargets = targets) {
                MatrixEntry_Expand(entry, pSources, sources.Length, pTargets, targets.Length);
            }
        }

        /// <summary>
        /// Fill an array with the target channels of a mix.
        /// </summary>
        [DllImport("CavernAmp.dll")]
        static extern unsafe void MatrixEntry_GetMixTargets(IntPtr entry, int index, int* targets);

        /// <summary>
        /// Add mixes of many source channels all being mixed to the same target channels.
        /// </summary>
        [DllImport("CavernAmp.dll")]
        static extern unsafe void MatrixEntry_Expand(IntPtr entry, int* sources, int sourceCount, int* targets, int targetCount);
        #endregion

        #region ConvolutionEntry
        /// <summary>
        /// Create a native convolution entry for a channel.
        /// </summary>
        /// <param name="channel">The channel affected by this filter</param>
        /// <param name="filter">The convolution filter samples</param>
        public static unsafe IntPtr ConvolutionEntry_Create(int channel, float[] filter) {
            fixed (float* pFilter = filter) {
                return ConvolutionEntry_Create(channel, pFilter, filter.Length);
            }
        }

        /// <summary>
        /// Get the channel affected by a convolution entry.
        /// </summary>
        /// <param name="entry">Native convolution entry handle</param>
        [DllImport("CavernAmp.dll")]
        public static extern int ConvolutionEntry_GetChannel(IntPtr entry);

        /// <summary>
        /// Get the number of samples in a convolution entry's filter.
        /// </summary>
        /// <param name="entry">Native convolution entry handle</param>
        [DllImport("CavernAmp.dll")]
        public static extern int ConvolutionEntry_GetFilterLength(IntPtr entry);

        /// <summary>
        /// Fill an array with a convolution entry's filter samples.
        /// </summary>
        /// <param name="entry">Native convolution entry handle</param>
        /// <param name="filter">Pre-allocated array, size = <see cref="ConvolutionEntry_GetFilterLength"/></param>
        public static unsafe void ConvolutionEntry_GetFilter(IntPtr entry, float[] filter) {
            fixed (float* pFilter = filter) {
                ConvolutionEntry_GetFilter(entry, pFilter);
            }
        }

        /// <summary>
        /// Create a native convolution entry for a channel.
        /// </summary>
        [DllImport("CavernAmp.dll")]
        static extern unsafe IntPtr ConvolutionEntry_Create(int channel, [In] float* filter, int length);

        /// <summary>
        /// Fill an array with a convolution entry's filter samples.
        /// </summary>
        [DllImport("CavernAmp.dll")]
        static extern unsafe void ConvolutionEntry_GetFilter(IntPtr entry, [Out] float* filter);
        #endregion
    }
}
