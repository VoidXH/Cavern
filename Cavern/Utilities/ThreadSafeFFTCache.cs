namespace Cavern.Utilities {
    /// <summary>
    /// Thread-safe version of <see cref="FFTCache"/>. Uses its own split cache arrays. Use one instance per thread.
    /// </summary>
    /// <remarks>With <see cref="CavernAmp"/>, all <see cref="FFTCache"/>s are thread-safe.</remarks>
    public sealed class ThreadSafeFFTCache : FFTCache {
        /// <summary>
        /// Preallocated even split arrays.
        /// </summary>
        internal override Complex[][] Even { get; } = new Complex[30][];

        /// <summary>
        /// Preallocated odd split arrays.
        /// </summary>
        internal override Complex[][] Odd { get; } = new Complex[30][];

        /// <summary>
        /// Thread-safe <see cref="FFTCache"/> constructor. Does not reference shared split arrays.
        /// </summary>
        public ThreadSafeFFTCache(int size) : base(size) { }
    }
}
