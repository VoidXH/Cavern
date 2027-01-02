using System;
using System.IO;

using Cavern.Format.Utilities;
using Cavern.Utilities;

namespace Cavern.Format.ConfigurationFile.ConvolutionBoxFormat {
    /// <summary>
    /// A single filter to be written into a <see cref="ConvolutionBoxFormatConfigurationFile"/>.
    /// </summary>
    abstract class CBFEntry {
        /// <summary>
        /// Export this filter.
        /// </summary>
        public void Write(Stream target) {
            if (CavernAmp.Available) {
                WriteNative(target);
                return;
            }

            WriteManaged(target);
        }

        /// <summary>
        /// Get the next entry from a <see cref="ConvolutionBoxFormatConfigurationFile"/> <paramref name="stream"/>.
        /// </summary>
        public static CBFEntry Read(Stream stream) {
            if (CavernAmp.Available) {
                return ReadNative(stream);
            }

            return stream.ReadByte() switch {
                0 => new MatrixEntry(stream),
                1 => new ConvolutionEntry(stream),
                _ => throw new NotImplementedException(),
            };
        }

        /// <summary>
        /// Export this filter using the managed implementation.
        /// </summary>
        protected abstract void WriteManaged(Stream target);

        /// <summary>
        /// Create a native representation of this entry for <see cref="WriteNative"/>.
        /// </summary>
        IntPtr CreateNative() {
            if (this is MatrixEntry matrix) {
                IntPtr entry = CavernAmp.MatrixEntry_Create();
                foreach ((int source, int[] targets) in matrix.Mixes) {
                    CavernAmp.MatrixEntry_Expand(entry, new int[] { source }, targets);
                }
                return entry;
            }
            ConvolutionEntry convolution = (ConvolutionEntry)this;
            return CavernAmp.ConvolutionEntry_Create(convolution.Channel, convolution.Filter);
        }

        /// <summary>
        /// Write this entry using the native CavernAmp implementation.
        /// </summary>
        void WriteNative(Stream target) {
            // The largest entry is a convolution entry: 1 type byte + 2 length fields + the filter samples.
            int length = this is ConvolutionEntry convolution ? 9 + 4 * convolution.Filter.Length : 1024;
            byte[] buffer = new byte[length];
            IntPtr entry = CreateNative();
            try {
                int written = CavernAmp.CBFEntry_Write(entry, buffer);
                if (written < 0) {
                    throw new IOException("The native CBF entry buffer was too small.");
                }
                target.Write(buffer, 0, written);
            } finally {
                CavernAmp.CBFEntry_Dispose(entry);
            }
        }

        /// <summary>
        /// Read the next entry using the native CavernAmp implementation.
        /// </summary>
        static CBFEntry ReadNative(Stream stream) {
            long start = stream.Position;
            int length = (int)(stream.Length - start);
            byte[] buffer = stream.ReadAllBytes(length);
            int position = 0;
            IntPtr entry = CavernAmp.CBFEntry_Read(buffer, ref position);
            if (entry == IntPtr.Zero) {
                throw new EndOfStreamException();
            }
            try {
                // Advance the managed stream past the entry that was read. ReadAllBytes already moved the stream to the end,
                // so seek back to the start plus the entry's size instead of seeking relative to the current position.
                stream.Seek(start + position, SeekOrigin.Begin);
                switch (CavernAmp.CBFEntry_GetType(entry)) {
                    case 0: {
                            MatrixEntry result = new MatrixEntry();
                            int count = CavernAmp.MatrixEntry_GetMixCount(entry);
                            for (int i = 0; i < count; i++) {
                                int source = CavernAmp.MatrixEntry_GetMixSource(entry, i);
                                int[] targets = new int[CavernAmp.MatrixEntry_GetMixTargetCount(entry, i)];
                                CavernAmp.MatrixEntry_GetMixTargets(entry, i, targets);
                                result.Expand(source, targets);
                            }
                            return result;
                        }
                    case 1: {
                            int channel = CavernAmp.ConvolutionEntry_GetChannel(entry);
                            float[] filter = new float[CavernAmp.ConvolutionEntry_GetFilterLength(entry)];
                            CavernAmp.ConvolutionEntry_GetFilter(entry, filter);
                            return new ConvolutionEntry(channel, filter);
                        }
                    default:
                        throw new NotImplementedException();
                }
            } finally {
                CavernAmp.CBFEntry_Dispose(entry);
            }
        }
    }
}
