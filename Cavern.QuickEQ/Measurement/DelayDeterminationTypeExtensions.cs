namespace Cavern.QuickEQ.Measurement {
    /// <summary>
    /// Extension methods for <see cref="DelayDeterminationType"/>.
    /// </summary>
    public static class DelayDeterminationTypeExtensions {
        /// <summary>
        /// Get a human-readable name for the delay determination type.
        /// </summary>
        public static string ToReadableString(this DelayDeterminationType type) => type switch {
            DelayDeterminationType.None => "None",
            DelayDeterminationType.Slope => "Slope",
            DelayDeterminationType.SlopeWindowed => "Slope (Windowed)",
            DelayDeterminationType.ImpulsePeak => "Impulse Peak",
            DelayDeterminationType.ImpulseEnvelopePeak => "Impulse Envelope Peak",
            DelayDeterminationType.ImpulsePeakBandpassed => "Impulse Peak (Bandpass)",
            _ => type.ToString()
        };
    }
}
