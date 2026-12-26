using System;
using UnityEngine;

namespace Cavern.QuickEQ.Sweeping {
    /// <summary>
    /// Measures the frequency response of selected output channels, one after another in the given order.
    /// Measures a subset compared to <see cref="SpeakerSweeper"/>.
    /// </summary>
    [AddComponentMenu("Audio/QuickEQ/Specified Speaker Sweeper")]
    public class SpecifiedSpeakerSweeper : SpeakerSweeper, IDisposable {
        /// <summary>
        /// Channel indices to sweep, in the order they are played back.
        /// </summary>
        [Tooltip("Channel indices to sweep, in the order they are played back.")]
        public int[] ChannelIndices;

        /// <inheritdoc/>
        protected override int[] MeasuredChannels => ChannelIndices ?? throw new ArgumentNullException(nameof(ChannelIndices));
    }
}
