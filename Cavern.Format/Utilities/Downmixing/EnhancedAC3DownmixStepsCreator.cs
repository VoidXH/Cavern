using Cavern.Channels;

namespace Cavern.Format.Utilities.Downmixing {
    /// <summary>
    /// Creates E-AC-3 downmix frames.
    /// </summary>
    public sealed class EnhancedAC3DownmixStepsCreator : DownmixStepsCreator {
        /// <inheritdoc/>
        public override int ChannelsPerStep => 4;

        /// <summary>
        /// Creates E-AC-3 downmix frames.
        /// </summary>
        public EnhancedAC3DownmixStepsCreator() : base(new (ReferenceChannel, ReferenceChannel)[] {
            (ReferenceChannel.TopFrontLeft, ReferenceChannel.FrontLeft),
            (ReferenceChannel.TopFrontRight, ReferenceChannel.FrontRight),
            (ReferenceChannel.TopFrontCenter, ReferenceChannel.FrontCenter),
            (ReferenceChannel.TopSideLeft, ReferenceChannel.SideLeft),
            (ReferenceChannel.TopSideRight, ReferenceChannel.SideRight),
            (ReferenceChannel.TopRearLeft, ReferenceChannel.SideLeft),
            (ReferenceChannel.TopRearRight, ReferenceChannel.SideRight),
            (ReferenceChannel.WideLeft, ReferenceChannel.SideLeft),
            (ReferenceChannel.WideRight, ReferenceChannel.SideRight),
            (ReferenceChannel.RearLeft, ReferenceChannel.SideLeft),
            (ReferenceChannel.RearRight, ReferenceChannel.SideRight),
        }) { }
    }
}
