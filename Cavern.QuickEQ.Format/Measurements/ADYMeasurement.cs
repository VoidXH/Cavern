using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

using Cavern.Channels;
using Cavern.Format.Exceptions;
using Cavern.Format.FilterSet;
using Cavern.Format.JSON;
using Cavern.QuickEQ.Measurement;
using Cavern.QuickEQ.SignalGeneration;
using Cavern.Utilities;
using Cavern.Waveforms;

namespace Cavern.Format.Measurements {
    /// <summary>
    /// Represents an Audyssey MultEQ XT32 measurement file containing impulse responses for multiple channels.
    /// </summary>
    public sealed class ADYMeasurement : Measurement {
        /// <summary>
        /// Which channels are present in this format and with what name.
        /// </summary>
        public override (Channel channel, string name)[] Channels { get; protected set; }

        /// <summary>
        /// Represents an Audyssey MultEQ XT32 measurement file containing impulse responses for multiple channels.
        /// </summary>
        public ADYMeasurement() { }

        /// <summary>
        /// Import an Audyssey MultEQ XT32 measurement file containing impulse responses for multiple channels.
        /// </summary>
        public ADYMeasurement(string path) => FromFile(path, true);

        /// <summary>
        /// Import an Audyssey MultEQ XT32 measurement file containing impulse responses for multiple channels.
        /// </summary>
        public ADYMeasurement(string path, bool multithreaded) => FromFile(path, multithreaded);

        /// <summary>
        /// Import an ADY measurement file.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void FromFile(string path) => ParseADY(new JsonFile(File.ReadAllText(path)), true);

        /// <summary>
        /// Import an ADY measurement file.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void FromFile(string path, bool multithreaded) => ParseADY(new JsonFile(File.ReadAllText(path)), multithreaded);

        /// <summary>
        /// Import an ADY measurement from a string.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void FromString(string jsonContent) => ParseADY(new JsonFile(jsonContent), true);

        /// <summary>
        /// Import an ADY measurement from a string.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void FromString(string jsonContent, bool multithreaded) => ParseADY(new JsonFile(jsonContent), multithreaded);

        /// <summary>
        /// Parse ADY <paramref name="json"/> into <see cref="MeasuredPosition"/>s.
        /// </summary>
        void ParseADY(JsonFile json, bool multithreaded) {
            object[] detectedChannels = (object[])json["detectedChannels"];
            if (detectedChannels.Length == 0) {
                throw new CorruptionException("No channels found in ADY file");
            }

            (ReferenceChannel reference, string name)[] channelData = detectedChannels.SelectArray(channel => {
                string commandId = (string)((JsonFile)channel)["commandId"];
                ReferenceChannel reference = MapReference(commandId);
                return (reference, commandId);
            });
            Channels = channelData.SelectArray(x => (new Channel(ChannelPrototype.Mapping[(int)x.reference]), x.name));

            string[] positions = ((JsonFile)((JsonFile)detectedChannels[0])["responseData"]).Elements.Select(x => x.Key).OrderBy(int.Parse).ToArray();

            SampleRate = 48000;
            int cacheSize = ((object[])((JsonFile)((JsonFile)detectedChannels[0])["responseData"])[positions[0]]).Length;
            if (multithreaded) {
                using FFTCachePool pool = new FFTCachePool(cacheSize);
                Positions = positions.SelectArray((positionKey, position) => {
                    MultichannelWaveform data = new MultichannelWaveform(BuildChannelImpulses(detectedChannels, channelData, positionKey, cacheSize));
                    return new MeasuredPosition(position, data, SampleRate, pool);
                });
            } else {
                FFTCache cache = new FFTCache(cacheSize);
                Positions = positions.SelectArray((positionKey, position) => {
                    MultichannelWaveform data = new MultichannelWaveform(BuildChannelImpulses(detectedChannels, channelData, positionKey, cacheSize));
                    return new MeasuredPosition(position, data, SampleRate, cache);
                });
            }
        }

        /// <summary>
        /// Get the impulse response of a single channel's <paramref name="channelData"/> at a given <paramref name="positionKey"/>.
        /// </summary>
        /// <returns>The measured impulse response, or <c>null</c> when the channel has no measured data for the position.</returns>
        /// <summary>
        /// Get the <see cref="ReferenceChannel"/> for an Audyssey MultEQ XT32 channel <paramref name="commandId"/>.
        /// </summary>
        /// <param name="commandId">Channel command identifier from the ADY file</param>
        static ReferenceChannel MapReference(string commandId) {
            if (string.IsNullOrEmpty(commandId)) {
                return ReferenceChannel.Unknown;
            }

            string sanitized = new string(commandId.TakeWhile(c => !char.IsDigit(c)).ToArray()).ToUpperInvariant();
            return sanitized switch {
                "FL" => ReferenceChannel.FrontLeft,
                "FR" => ReferenceChannel.FrontRight,
                "C" => ReferenceChannel.FrontCenter,
                "SW" => ReferenceChannel.ScreenLFE,
                "SLA" => ReferenceChannel.SideLeft,
                "SL" => ReferenceChannel.SideLeft,
                "SRA" => ReferenceChannel.SideRight,
                "SR" => ReferenceChannel.SideRight,
                "SBL" => ReferenceChannel.RearLeft,
                "SBR" => ReferenceChannel.RearRight,
                "TFL" => ReferenceChannel.TopFrontLeft,
                "TFR" => ReferenceChannel.TopFrontRight,
                "TRL" => ReferenceChannel.TopRearLeft,
                "TRR" => ReferenceChannel.TopRearRight,
                "FHL" => ReferenceChannel.TopFrontLeft,
                "FHR" => ReferenceChannel.TopFrontRight,
                "CH" => ReferenceChannel.TopFrontCenter,
                "TML" => ReferenceChannel.TopSideLeft,
                "TMR" => ReferenceChannel.TopSideRight,
                "FWL" => ReferenceChannel.WideLeft,
                "FWR" => ReferenceChannel.WideRight,
                "RHL" => ReferenceChannel.TopRearLeft,
                "RHR" => ReferenceChannel.TopRearRight,
                "TS" => ReferenceChannel.GodsVoice,
                _ => ReferenceChannel.Unknown
            };
        }

        static float[] GetImpulseResponse(JsonFile channelData, string positionKey) {
            float[] result = null;
            if (channelData.ContainsKey("responseData")) {
                object value = channelData["responseData"];
                if (value is JsonFile responseData && responseData.ContainsKey(positionKey)) {
                    object samplesObj = responseData[positionKey];
                    if (samplesObj is object[] samples && samples.Length > 0) {
                        result = new float[samples.Length];
                        if (samples[0] is string) {
                            for (int i = 0; i < samples.Length; i++) {
                                result[i] = float.Parse((string)samples[i], CultureInfo.InvariantCulture);
                            }
                        } else {
                            for (int i = 0; i < samples.Length; i++) {
                                result[i] = (float)(double)samples[i];
                            }
                        }
                    }
                }
            }
            return result;
        }

        /// <summary>
        /// Build the impulse response for every channel at <paramref name="positionKey"/>.
        /// </summary>
        /// <remarks>Unmeasured subwoofers inherit the measured subwoofer's impulse response when it is the only subwoofer
        /// with data; every other unmeasured channel gets the identity (Dirac-delta) impulse, i.e. "no correction".</remarks>
        static float[][] BuildChannelImpulses(object[] detectedChannels, (ReferenceChannel reference, string name)[] channelData, string positionKey, int cacheSize) {
            int count = detectedChannels.Length;
            float[][] irs = new float[count][];
            for (int i = 0; i < count; i++) {
                irs[i] = GetImpulseResponse((JsonFile)detectedChannels[i], positionKey);
            }
            float[] sharedSubwooferImpulse = null;
            int subwoofersWithData = 0;
            for (int i = 0; i < count; i++) {
                if (channelData[i].reference == ReferenceChannel.ScreenLFE && irs[i] != null) {
                    sharedSubwooferImpulse = irs[i];
                    subwoofersWithData++;
                }
            }
            if (subwoofersWithData != 1) {
                sharedSubwooferImpulse = null;
            }
            for (int i = 0; i < count; i++) {
                float[] impulse = irs[i];
                if (impulse == null) {
                    if (channelData[i].reference == ReferenceChannel.ScreenLFE && sharedSubwooferImpulse != null) {
                        impulse = sharedSubwooferImpulse;
                    } else {
                        impulse = WaveformGenerator.DiracDelta(cacheSize); // "no correction"
                    }
                }
                irs[i] = impulse;
            }
            return irs;
        }
    }
}
