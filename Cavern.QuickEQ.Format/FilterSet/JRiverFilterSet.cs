using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

using Cavern.Channels;
using Cavern.QuickEQ.Equalization;
using Cavern.Utilities;

namespace Cavern.Format.FilterSet {
    /// <summary>
    /// Generates convolution filters and sample-rate-specific configurations for JRiver Media Center.
    /// </summary>
    public class JRiverFilterSet : EqualizerFilterSet {
        /// <inheritdoc/>
        public override string FileExtension => "cfg";

        /// <summary>
        /// Generates convolution filters and sample-rate-specific configurations for JRiver Media Center.
        /// </summary>
        public JRiverFilterSet(int channels, int sampleRate) : base(channels, sampleRate) { }

        /// <summary>
        /// Generates convolution filters and sample-rate-specific configurations for JRiver Media Center.
        /// </summary>
        public JRiverFilterSet(ReferenceChannel[] channels, int sampleRate) : base(channels, sampleRate) { }

        /// <inheritdoc/>
        public override void Export(string path) {
            string folder = Path.GetDirectoryName(path) ?? string.Empty,
                fileNameBase = Path.GetFileNameWithoutExtension(path),
                channelLayout = GetChannelLayout();
            for (int i = 0; i < exports.Length; i++) {
                int sampleRate = exports[i].sampleRate;
                string configBase = $"{fileNameBase}_{channelLayout}_{exports[i].rateName}",
                    waveFileName = configBase + ".wav";
                float[][] filters = new float[Channels.Length][];
                for (int j = 0; j < filters.Length; j++) {
                    EqualizerChannelData channel = (EqualizerChannelData)Channels[j];
                    filters[j] = channel.curve.GetConvolution(sampleRate, exports[i].length, QMath.DbToGain((float)channel.gain));
                    int scaledDelay = (int)Math.Round(channel.delaySamples * (double)sampleRate / SampleRate);
                    WaveformUtils.Delay(filters[j], scaledDelay);
                }
                RIFFWaveWriter.Write(Path.Combine(folder, waveFileName), filters, sampleRate, BitDepth.Float32);
                File.WriteAllLines(Path.Combine(folder, configBase + ".cfg"), GetConfig(sampleRate, waveFileName));
            }
        }

        /// <summary>
        /// Build a JRiver configuration for the generated multichannel waveform.
        /// </summary>
        List<string> GetConfig(int sampleRate, string waveFileName) {
            StringBuilder delays = new StringBuilder("0");
            for (int i = 1; i < Channels.Length; i++) {
                delays.Append(" 0");
            }
            List<string> config = new List<string> {
                $"{sampleRate} {Channels.Length} {Channels.Length} 0",
                delays.ToString(),
                delays.ToString()
            };
            for (int i = 0; i < Channels.Length; i++) {
                config.Add(waveFileName);
                config.Add(i.ToString(System.Globalization.CultureInfo.InvariantCulture));
                config.Add($"{i}.0");
                config.Add($"{i}.0");
            }
            return config;
        }

        /// <summary>
        /// Get the channel layout suffix required in JRiver's automatic filter selection file name.
        /// </summary>
        string GetChannelLayout() {
            int lowFrequencyEffectsChannels = 0;
            for (int i = 0; i < Channels.Length; i++) {
                if (Channels[i].reference == ReferenceChannel.ScreenLFE) {
                    lowFrequencyEffectsChannels++;
                }
            }
            return $"{Channels.Length - lowFrequencyEffectsChannels}.{lowFrequencyEffectsChannels}";
        }

        /// <summary>
        /// Sample rates and convolution lengths supported by JRiver's automatic filter selection.
        /// </summary>
        static readonly (int sampleRate, string rateName, int length)[] exports = {
            (44100, "441", 32768),
            (48000, "48", 32768),
            (88200, "882", 65536),
            (96000, "96", 65536),
            (176400, "176", 131072),
            (192000, "192", 131072),
            (352800, "352", 262144),
            (384000, "384", 262144),
        };
    }
}
