namespace Test.Cavern;

/// <summary>
/// Functions that generate test data.
/// </summary>
public static class Generators {
    /// <summary>
    /// Generate a <paramref name="count"/> of random values.
    /// </summary>
    public static float[] Random(int count) {
        float[] result = new float[count];
        Random random = new();
        for (int i = 0; i < result.Length; i++) {
            result[i] = random.NextSingle();
        }
        return result;
    }
}
