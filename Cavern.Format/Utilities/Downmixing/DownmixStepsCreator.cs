using System.Collections.Generic;
using System.Linq;

using Cavern.Channels;
using Cavern.Format.Exceptions;
using Cavern.Utilities;
using Cavern.Waveforms;

namespace Cavern.Format.Utilities.Downmixing {
    /// <summary>
    /// Creates downmixes that recover more channels in each applied step.
    /// </summary>
    public abstract class DownmixStepsCreator {
        /// <summary>
        /// Number of channels processed per downmix step.
        /// </summary>
        public abstract int ChannelsPerStep { get; }

        /// <summary>
        /// Which channel is downmixed into which other, in priority order.
        /// </summary>
        protected IReadOnlyList<(ReferenceChannel from, ReferenceChannel to)> Steps { get; }

        /// <summary>
        /// Creates downmixes that recover more channels in each applied step.
        /// </summary>
        protected DownmixStepsCreator(IReadOnlyList<(ReferenceChannel from, ReferenceChannel to)> steps) => Steps = steps;

        /// <summary>
        /// Creates downmix steps for the given mix. Each step contains up to <see cref="ChannelsPerStep"/>
        /// channels whose pairing downmixes were applied to the in-memory mix right after emitting the step.
        /// </summary>
        public MultichannelWaveformMix[] Downmix(MultichannelWaveformMix source) {
            List<(ReferenceChannel from, ReferenceChannel to)[]> targetsByStep =
                GetResultingSteps(new HashSet<ReferenceChannel>(source.Layout));
            List<MultichannelWaveformMix> result = new List<MultichannelWaveformMix>();
            MultichannelWaveformMix current = (MultichannelWaveformMix)source.Clone();

            for (int stepIndex = 0; stepIndex < targetsByStep.Count; stepIndex++) {
                ReferenceChannel[] sortedLayout = GetStepChannels(targetsByStep[stepIndex]);
                float[][] stepData = new float[sortedLayout.Length][];
                for (int i = 0; i < sortedLayout.Length; i++) {
                    stepData[i] = current[sortedLayout[i]].FastClone();
                }

                result.Add(new MultichannelWaveformMix(stepData, sortedLayout));
                current = DownmixStep(current, targetsByStep[stepIndex]);
            }

            float[][] remainderData = new float[current.Layout.Count][];
            for (int i = 0; i < current.Layout.Count; i++) {
                remainderData[i] = current[i].FastClone();
            }
            result.Add(new MultichannelWaveformMix(remainderData, current.Layout.ToList()));
            result.Reverse();
            return result.ToArray();
        }

        /// <summary>
        /// Returns the channels each created downmix step will hold for a mix containing <paramref name="channels"/>.
        /// Each entry holds the channels of one downmix step, in the order the steps are created.
        /// </summary>
        public ReferenceChannel[][] GetResultingSteps(IEnumerable<ReferenceChannel> channels) {
            HashSet<ReferenceChannel> available = new HashSet<ReferenceChannel>(channels);
            List<(ReferenceChannel from, ReferenceChannel to)[]> targetsByStep = GetResultingSteps(available);
            List<ReferenceChannel[]> result = new List<ReferenceChannel[]> {
                channels.Where(available.Contains).ToArray()
            };
            for (int i = targetsByStep.Count - 1; i >= 0; i--) {
                result.Add(GetStepChannels(targetsByStep[i]));
            }
            return result.ToArray();
        }

        /// <summary>
        /// Creates a new multichannel waveform mix with specified channels mixed into target channels, removing the source channels.
        /// </summary>
        static MultichannelWaveformMix DownmixStep(MultichannelWaveformMix from, params (ReferenceChannel from, ReferenceChannel to)[] targets) {
            MultichannelWaveformMix result = (MultichannelWaveformMix)from.Clone();
            HashSet<int> sourcesToRemove = new HashSet<int>();
            foreach ((ReferenceChannel source, ReferenceChannel target) in targets) {
                int sourceIndex = result.Layout.IndexOf(source);
                if (sourceIndex < 0) {
                    throw new InvalidChannelException(source.ToString());
                }

                int targetIndex = result.Layout.IndexOf(target);
                if (targetIndex < 0) {
                    throw new InvalidChannelException(target.ToString());
                }

                WaveformUtils.Mix(result[sourceIndex], result[targetIndex]);
                sourcesToRemove.Add(sourceIndex);
            }

            result.RemoveChannels(sourcesToRemove);
            return result;
        }

        /// <summary>
        /// Flattens the channels participating in a downmix step, preserving pair order.
        /// </summary>
        /// <param name="targets">The target pairs selected for a downmix step, in reverse priority order.</param>
        static ReferenceChannel[] GetStepChannels((ReferenceChannel from, ReferenceChannel to)[] targets) {
            List<ReferenceChannel> stepChannels = new List<ReferenceChannel>();
            for (int i = targets.Length - 1; i >= 0; i--) {
                (ReferenceChannel from, ReferenceChannel to) = targets[i];
                stepChannels.Add(to);
                stepChannels.Add(from);
            }
            return stepChannels.ToArray();
        }

        /// <summary>
        /// Selects the target pairs for each downmix step and removes their sources from <paramref name="available"/>.
        /// </summary>
        /// <param name="available">The channels present in the source mix, updated by removing selected sources.</param>
        List<(ReferenceChannel from, ReferenceChannel to)[]> GetResultingSteps(HashSet<ReferenceChannel> available) {
            int pairsPerStep = ChannelsPerStep / 2;
            List<(ReferenceChannel from, ReferenceChannel to)[]> targetsByStep = new List<(ReferenceChannel from, ReferenceChannel to)[]>();

            for (int stepIndex = Steps.Count - 1; stepIndex >= 0;) {
                List<(ReferenceChannel from, ReferenceChannel to)> targets = new List<(ReferenceChannel from, ReferenceChannel to)>();
                while (targets.Count < pairsPerStep && stepIndex >= 0) {
                    (ReferenceChannel from, ReferenceChannel to) = Steps[stepIndex];
                    if (available.Contains(from) && available.Contains(to)) {
                        targets.Add((from, to));
                    }
                    stepIndex--;
                }

                if (targets.Count > 0) {
                    targetsByStep.Add(targets.ToArray());
                    foreach ((ReferenceChannel from, ReferenceChannel to) in targets) {
                        available.Remove(from);
                    }
                }
            }

            return targetsByStep;
        }
    }
}
