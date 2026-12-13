using System;
using System.Collections.Generic;

using Cavern.Filters;
using Cavern.Filters.Utilities;
using Cavern.QuickEQ.Crossover;
using Cavern.QuickEQ.Crossover.Enums;
using Cavern.Utilities;

using Crossover = Cavern.QuickEQ.Crossover.Crossover;

namespace Cavern.Format.ConfigurationFile.Presets {
    /// <summary>
    /// An added crossover step to a <see cref="ConfigurationFile"/> filter graph.
    /// </summary>
    public class CrossoverFilterSet : FilterSetPreset {
        /// <summary>
        /// Gain for each crossovered channel before being mixed to the target channel(s).
        /// </summary>
        public double CrossoverGain { get; set; } = -10;

        /// <summary>
        /// Apply this filter on each crossovered signal in addition to the crossover.
        /// </summary>
        public Filter OnCrossovered { get; set; }

        /// <summary>
        /// Apply this filter on each LFE input.
        /// </summary>
        public Filter OnLFEInput { get; set; }

        /// <summary>
        /// Apply this filter on the combined post-crossover LFE signal (all crossovered bass and LFE).
        /// </summary>
        public Filter OnEntireBass { get; set; }

        /// <summary>
        /// User-defined name of this crossover that will be given to the created split point.
        /// </summary>
        readonly string name;

        /// <summary>
        /// Crossover implementation algorithm.
        /// </summary>
        readonly Crossover generator;

        /// <summary>
        /// Sample rate of the DSP this filter set is applied to.
        /// </summary>
        readonly int sampleRate;

        /// <summary>
        /// If the crossover <see cref="generator"/> can only be implemented as a convolution, this will be its sample count.
        /// </summary>
        readonly int filterLength;

        /// <summary>
        /// An added crossover step to a <see cref="ConfigurationFile"/> filter graph.
        /// </summary>
        /// <param name="name">User-defined name of this crossover that will be given to the created split point</param>
        /// <param name="type">Crossover implementation algorithm</param>
        /// <param name="sampleRate">Sample rate of the DSP this filter set is applied to</param>
        /// <param name="filterLength">If the crossover <paramref name="type"/> can only be implemented as a convolution,
        /// this will be its sample count</param>
        /// <param name="mixing">Which channels to mix to, and which channels to mix from at what crossover frequency</param>
        public CrossoverFilterSet(string name, CrossoverType type, int sampleRate, int filterLength, CrossoverDescription mixing) {
            this.name = name;
            generator = Crossover.Create(type, mixing);
            this.sampleRate = sampleRate;
            this.filterLength = filterLength;
        }

        /// <summary>
        /// An added crossover step to a <see cref="ConfigurationFile"/> filter graph.
        /// </summary>
        /// <param name="name">User-defined name of this crossover that will be given to the created split point</param>
        /// <param name="type">Crossover implementation algorithm</param>
        /// <param name="sampleRate">Sample rate of the DSP this filter set is applied to</param>
        /// <param name="filterLength">If the crossover <paramref name="type"/> can only be implemented as a convolution,
        /// this will be its sample count</param>
        /// <param name="mixing">Which channels to mix to, and which channels to mix from at what crossover frequency</param>
        /// <param name="order">Filter order (must be even, 2 = 12 dB/octave). Only used for Biquad and SyntheticBiquad types.</param>
        /// <param name="slope">Crossover slope type. Only used for Biquad and SyntheticBiquad types.</param>
        public CrossoverFilterSet(string name, CrossoverType type, int sampleRate, int filterLength, CrossoverDescription mixing, int order, CrossoverSlope slope) {
            this.name = name;
            generator = Crossover.Create(type, mixing, order, slope);
            this.sampleRate = sampleRate;
            this.filterLength = filterLength;
        }

        /// <summary>
        /// An added crossover step to a <see cref="ConfigurationFile"/> filter graph.
        /// </summary>
        /// <param name="name">User-defined name of this crossover that will be given to the created split point</param>
        /// <param name="crossover">Fetch crossover data from this</param>
        /// <param name="sampleRate">Sample rate of the DSP this filter set is applied to</param>
        /// <param name="filterLength">If the <paramref name="crossover"/> can only be implemented as a convolution,
        /// this will be its sample count</param>
        public CrossoverFilterSet(string name, Crossover crossover, int sampleRate, int filterLength) {
            this.name = name;
            generator = crossover;
            this.sampleRate = sampleRate;
            this.filterLength = filterLength;
        }

        /// <inheritdoc/>
        public override void Add(ConfigurationFile file, int index) {
            file.AddSplitPoint(index, name);
            int[] outputs = generator.Mixing.GetOutputs();
            if (outputs.Length == 0) {
                return;
            }

            IFilterGraphNode lowpassMix;
            if (outputs.Length == 1) {
                IFilterGraphNode lfeInput = file.GetSplitPointRoot(index, outputs[0]);
                IFilterGraphNode lfeOutput = lfeInput.Children[0];
                lowpassMix = lfeOutput.AddParent(new Gain(CrossoverGain)); // Final mixing gain
                if (OnLFEInput != null) {
                    lfeInput.AddBeforeChildren((Filter)OnLFEInput.Clone(), true);
                }
                if (OnEntireBass != null) {
                    lfeOutput.AddAfterParents((Filter)OnEntireBass.Clone(), true);
                }
            } else {
                FilterGraphNode lfeMerge = new FilterGraphNode(new BypassFilter("LFE merge"));
                for (int i = 0; i < outputs.Length; i++) {
                    IFilterGraphNode root = file.GetSplitPointRoot(index, outputs[i]);
                    root.AddBeforeChildren(lfeMerge);
                    if (OnLFEInput != null) {
                        root.AddBeforeChildren((Filter)OnLFEInput.Clone(), true);
                    }
                }
                lowpassMix = new FilterGraphNode(new Gain(CrossoverGain + QMath.GainToDb(1 / MathF.Sqrt(outputs.Length))));
                lfeMerge.AddParent(lowpassMix);
                if (OnEntireBass != null) {
                    lfeMerge.AddBeforeChildren((Filter)OnEntireBass.Clone(), true);
                }
            }

            if (OnCrossovered != null) {
                lowpassMix.AddBeforeChildren((Filter)OnCrossovered.Clone(), true);
            }

            (float frequency, int[])[] groups = generator.CrossoverGroups;
            for (int i = 0; i < groups.Length; i++) {
                float freq = groups[i].frequency;
                int[] channels = groups[i].Item2;
                for (int j = 0; j < channels.Length; j++) {
                    Filter lowpass = (Filter)generator.GetLowpassOptimized(sampleRate, freq, filterLength).Clone();
                    IFilterGraphNode root = file.GetSplitPointRoot(index, channels[j]);
                    FilterGraphNode lowpassNode = (FilterGraphNode)((FilterGraphNode)root).AddChild(lowpass, true);
                    lowpassNode.AddChild((FilterGraphNode)lowpassMix);
                }
            }

            (bool mixHere, float freq)[] mixing = generator.Mixing.Mixing;
            for (int i = 0; i < mixing.Length; i++) {
                float freq = mixing[i].freq;
                if (freq <= 0) {
                    continue;
                }

                Filter highpass = generator.GetHighpassOptimized(sampleRate, freq, filterLength);
                IFilterGraphNode root = file.GetSplitPointRoot(index, i);
                FilterGraphNode rootOutput = RootOutputChannel(root);
                root.DetachChild(rootOutput, false);
                FilterGraphNode highpassNode = (FilterGraphNode)((FilterGraphNode)root).AddChild(highpass, true);
                highpassNode.AddChild(rootOutput);
            }
        }

        /// <summary>
        /// Get the closing <see cref="OutputChannel"/> child of a root node.
        /// </summary>
        FilterGraphNode RootOutputChannel(IFilterGraphNode root) {
            for (int i = 0; i < root.Children.Count; i++) {
                if (root.Children[i].Filter is OutputChannel) {
                    return (FilterGraphNode)root.Children[i];
                }
            }
            throw new InvalidOperationException("Root node has no closing OutputChannel.");
        }

        /// <summary>
        /// Get the most quickly processed version of this crossover's lowpass.
        /// </summary>
        /// <param name="frequency">Lowpass cutoff point</param>
        public Filter GetLowpassOptimized(float frequency) => generator.GetLowpassOptimized(sampleRate, frequency, filterLength);

        /// <summary>
        /// Get the most quickly processed version of this crossover's highpass.
        /// </summary>
        /// <param name="frequency">Highpass cutoff point</param>
        public Filter GetHighpassOptimized(float frequency) => generator.GetHighpassOptimized(sampleRate, frequency, filterLength);
    }
}
