using System;
using System.Collections.Generic;
using System.Linq;

using Cavern.Channels;
using Cavern.Utilities;

namespace Cavern.Waveforms {
    /// <summary>
    /// Contains multiple waveforms of the same length with associated reference channels.
    /// </summary>
    public class MultichannelWaveformMix : MultichannelWaveform {
        /// <summary>
        /// The reference channel layout for each channel in the waveform.
        /// </summary>
        public IReadOnlyList<ReferenceChannel> Layout { get; private set; }

        /// <summary>
        /// Gets the waveform data for a specific reference channel.
        /// </summary>
        public float[] this[ReferenceChannel channel] {
            get {
                int index = Layout.IndexOf(channel);
                if (index < 0) {
                    throw new KeyNotFoundException($"Channel {channel} not found in layout.");
                }
                return this[index];
            }
        }

        /// <summary>
        /// Construct a multichannel mix from multiple mono waveforms and their reference channels.
        /// </summary>
        /// <param name="source">The channel data.</param>
        /// <param name="layout">The reference channel layout for each channel.</param>
        /// <exception cref="ArgumentException">Thrown when the number of channels doesn't match the source array length.</exception>
        public MultichannelWaveformMix(float[][] source, IReadOnlyList<ReferenceChannel> layout) : base(source) {
            if (source.Length != layout.Count) {
                throw new ArgumentException("Number of channels must match number of source arrays.");
            }
            Layout = layout;
        }

        /// <summary>
        /// Construct an empty multichannel mix of a given size.
        /// </summary>
        /// <param name="layout">The reference channel layout for each channel.</param>
        /// <param name="samplesPerChannel">Number of samples per channel.</param>
        public MultichannelWaveformMix(IReadOnlyList<ReferenceChannel> layout, int samplesPerChannel) : base(layout.Count, samplesPerChannel) => Layout = layout;

        /// <summary>
        /// Construct a multichannel mix from an interlaced multichannel signal.
        /// </summary>
        /// <param name="source">Interleaved source data.</param>
        /// <param name="layout">The reference channel layout for each channel.</param>
        public MultichannelWaveformMix(float[] source, IReadOnlyList<ReferenceChannel> layout) : base(source, layout.Count) => Layout = layout;

        /// <inheritdoc/>
        public override object Clone() => new MultichannelWaveformMix(data.DeepCopy2D(), Layout.ToArray());

        /// <inheritdoc/>
        public override void RemoveChannels(HashSet<int> indices) {
            base.RemoveChannels(indices);
            List<ReferenceChannel> newLayout = new List<ReferenceChannel>();
            for (int i = 0; i < Layout.Count; i++) {
                if (!indices.Contains(i)) {
                    newLayout.Add(Layout[i]);
                }
            }
            Layout = newLayout;
        }
    }
}