using System.Collections.Generic;
using System.IO;
using System.Linq;

using Cavern.Channels;
using Cavern.Filters;
using Cavern.Filters.Utilities;
using Cavern.Format.ConfigurationFile.ConvolutionBoxFormat;
using Cavern.Format.Exceptions;
using Cavern.Format.FilterSet;
using Cavern.Format.Utilities;
using Cavern.Utilities;

namespace Cavern.Format.ConfigurationFile {
    /// <summary>
    /// A file format only supporting matrix mixing and convolution filters.
    /// </summary>
    public sealed class ConvolutionBoxFormatConfigurationFile : ConfigurationFile {
        /// <summary>
        /// CBFM marker.
        /// </summary>
        public static readonly int syncWord = 0x4D464243;

        /// <summary>
        /// File extension of Convolution Box Format configuration files. No dot before the extension.
        /// </summary>
        public static string Extension => "cbf";

        /// <inheritdoc/>
        public override string FileExtension => Extension;

        /// <summary>
        /// Sample rate of the convolution filters used.
        /// </summary>
        public int SampleRate { get; private set; }

        /// <summary>
        /// Convert an<paramref name="other"/> configuration file to Convolution Box Format with the default convoltion length of
        /// 65536 samples.
        /// </summary>
        public ConvolutionBoxFormatConfigurationFile(ConfigurationFile other, int sampleRate) : this(other, sampleRate, 65536) { }

        /// <summary>
        /// Convert an<paramref name="other"/> configuration file to Convolution Box Format with a custom
        /// <paramref name="convolutionLength"/>.
        /// </summary>
        public ConvolutionBoxFormatConfigurationFile(ConfigurationFile other, int sampleRate, int convolutionLength) : base(other) {
            SampleRate = sampleRate;
            MergeSplitPoints();
            Optimize();
            SplitPoints[0].Roots.ConvertToConvolution(sampleRate, convolutionLength);
        }

        /// <summary>
        /// Create an empty file for a custom channel count.
        /// </summary>
        public ConvolutionBoxFormatConfigurationFile(string name, int sampleRate, int channelCount) : base(name, channelCount) {
            SampleRate = sampleRate;
            FinishEmpty();
        }

        /// <summary>
        /// Create an empty file for a custom layout.
        /// </summary>
        public ConvolutionBoxFormatConfigurationFile(string name, int sampleRate, ReferenceChannel[] inputs) : base(name, inputs) {
            SampleRate = sampleRate;
            FinishEmpty(inputs);
        }

        /// <summary>
        /// Read a Convolution Box Format from a file.
        /// </summary>
        public ConvolutionBoxFormatConfigurationFile(string path) : base(Path.GetFileNameWithoutExtension(path), Parse(path)) {
            // Dirty way of reading the sample rate after parsing
            using FileStream stream = File.OpenRead(path);
            stream.Position = 4;
            SampleRate = stream.ReadInt32();
            Optimize();
        }

        /// <summary>
        /// Read a Convolution Box Format from a <paramref name="stream"/>.
        /// </summary>
        /// <param name="stream">Stream to read the format from. It must support seeking, since the sample rate is read after parsing.</param>
        /// <param name="name">Name of the resulting configuration file.</param>
        public ConvolutionBoxFormatConfigurationFile(Stream stream, string name) : base(name, Parse(stream)) {
            // Dirty way of reading the sample rate after parsing
            stream.Position = 4;
            SampleRate = stream.ReadInt32();
            Optimize();
        }

        /// <summary>
        /// Parses a Convolution Box Format file to a filter graph, returns its root nodes.
        /// </summary>
        /// <remarks>Merge nodes can be created, calling <see cref="ConfigurationFile.Optimize()"/> is recommended.</remarks>
        static (string, IFilterGraphNode)[] Parse(string path) {
            using FileStream stream = File.OpenRead(path);
            return Parse(stream);
        }

        /// <summary>
        /// Parses a Convolution Box Format <paramref name="stream"/> to a filter graph, returns its root nodes.
        /// </summary>
        /// <remarks>Merge nodes can be created, calling <see cref="ConfigurationFile.Optimize()"/> is recommended.</remarks>
        static (string, IFilterGraphNode)[] Parse(Stream stream) {
            if (stream.ReadInt32() != syncWord) {
                throw new SyncException();
            }
            int sampleRate = stream.ReadInt32(),
                entries = stream.ReadInt32();
            List<(int index, IFilterGraphNode root)> inputChannels = new List<(int, IFilterGraphNode)>();
            Dictionary<int, IFilterGraphNode> lastNodes = new Dictionary<int, IFilterGraphNode>();
            IFilterGraphNode GetChannel(int index) { // Get an actual channel's last node
                if (lastNodes.ContainsKey(index)) {
                    return lastNodes[index];
                }
                IFilterGraphNode newChannel = new FilterGraphNode(new InputChannel("CH" + (index + 1)));
                inputChannels.Add((index, newChannel));
                return newChannel;
            }

#if DEBUG // Seeing all entries is better for debugging, but hurts memory usage
            CBFEntry[] allEntries = Enumerable.Range(0, entries).SelectArray(x => CBFEntry.Read(stream));
#endif
            for (int i = 0; i < entries; i++) {
#if DEBUG
                CBFEntry entry = allEntries[i];
#else
                CBFEntry entry = CBFEntry.Read(stream);
#endif
                if (entry is MatrixEntry matrix) {
                    Dictionary<int, IFilterGraphNode> createdNodes = new Dictionary<int, IFilterGraphNode>();
                    for (int mix = 0, c = matrix.Mixes.Count; mix < c; mix++) {
                        (int source, int[] targets) = matrix.Mixes[mix];
                        for (int target = 0; target < targets.Length; target++) {
                            IFilterGraphNode sourceNode = lastNodes.ContainsKey(source) ?
                                lastNodes[source] : (lastNodes[source] = GetChannel(source));
                            IFilterGraphNode targetNode = createdNodes.ContainsKey(targets[target]) ?
                                createdNodes[targets[target]] : (createdNodes[targets[target]] = new FilterGraphNode(null));
                            sourceNode.AddChild(targetNode);
                        }
                    }
                    foreach (KeyValuePair<int, IFilterGraphNode> node in createdNodes) {
                        lastNodes[node.Key] = node.Value;
                    }
                } else if (entry is ConvolutionEntry convolution) {
                    IFilterGraphNode last = lastNodes.ContainsKey(convolution.Channel) ?
                        lastNodes[convolution.Channel] : GetChannel(convolution.Channel);
                    FastConvolver filter = new FastConvolver(convolution.Filter, sampleRate, 0);
                    if (last.Filter == null) {
                        last.Filter = filter;
                    } else {
                        lastNodes[convolution.Channel] = last.AddChild(filter);
                    }
                }
            }

            inputChannels.Sort((a, b) => a.index.CompareTo(b.index));
            foreach (KeyValuePair<int, IFilterGraphNode> node in lastNodes) {
                if (node.Key >= 0) {
                    OutputChannel outputFilter = new OutputChannel((InputChannel)inputChannels[node.Key].root.Filter);
                    if (node.Value.Filter == null && node.Value.Children.Count == 0) { // Only overwrite dead ends with outputs
                        node.Value.Filter = outputFilter;
                    } else {
                        node.Value.AddChild(outputFilter);
                    }
                }
            }
            return inputChannels.SelectArray(x => (((InputChannel)x.root.Filter).Name, x.root));
        }

        /// <inheritdoc/>
        public override void Export(string path) {
            using FileStream file = File.Open(path, FileMode.Create);
            Export(file);
        }

        /// <inheritdoc/>
        public override void Export(Stream stream) {
            ValidateForExport();
            (IFilterGraphNode node, int channel)[] exportOrder = GetExportOrder();
            List<CBFEntry> entries = new List<CBFEntry>();
            for (int i = 0; i < exportOrder.Length; i++) {
                int channel = exportOrder[i].channel;
                // Keeping only incoming nodes is a full solution - optimizing for that few bytes of space would be possible if you're bored
                int[] parents = GetExportedParents(exportOrder, i);
                if (parents.Length == 0 || (parents.Length == 1 && parents[0] == channel)) {
                    // If there are no parents or the single parent is from the same channel, don't mix
                } else {
                    MatrixEntry mixer = new MatrixEntry();
                    mixer.Expand(parents, channel);
                    entries.Add(mixer);
                }

                Filter filter = exportOrder[i].node.Filter;
                if (filter is FastConvolver fastConvolver) {
                    entries.Add(new ConvolutionEntry(channel, fastConvolver.Impulse));
                } else if (filter is Convolver convolver) {
                    entries.Add(new ConvolutionEntry(channel, convolver.Impulse));
                }
            }

            stream.WriteAny(syncWord);
            stream.WriteAny(SampleRate);
            int count = entries.Count;
            stream.WriteAny(count);
            for (int i = 0; i < count; i++) {
                entries[i].Write(stream);
            }
        }

        /// <summary>
        /// Throw an <see cref="UnsupportedFilterForExportException"/> if it's not a convolution or a merge point.
        /// </summary>
        void ValidateForExport() {
            foreach (FilterGraphNode node in SplitPoints[0].Roots.MapGraph()) {
                if (!(node.Filter is BypassFilter) && !(node.Filter is Convolver) && !(node.Filter is FastConvolver)) {
                    throw new UnsupportedFilterException(node.Filter);
                }
            }
        }
    }
}
