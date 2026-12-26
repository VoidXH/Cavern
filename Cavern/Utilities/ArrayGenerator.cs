namespace Cavern.Utilities {
    /// <summary>
    /// Repetitive array generation functions.
    /// </summary>
    public static class ArrayGenerator {
        /// <summary>
        /// Creates an array of consecutive integers from 0 (inclusive) to the required <paramref name="count"/> (exclusive).
        /// </summary>
        public static int[] Range(int count) {
            int[] result = new int[count];
            for (int i = 0; i < count; i++) {
                result[i] = i;
            }
            return result;
        }
    }
}
