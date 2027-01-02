#ifndef CHANNELPROTOTYPE_H
#define CHANNELPROTOTYPE_H

#include <string>
#include <vector>

#include "../../export.h"
#include "referenceChannel.h"

/// \brief Light audio channel information structure.
struct DLL_EXPORT ChannelPrototype {
    /// Horizontal axis angle.
    float Y;

    /// Vertical axis angle.
    float X;

    /// Channel name.
    std::string Name;

    /// True if the channel is used for Low Frequency Effects.
    bool LFE;

    /// Mute status.
    /// \remarks Some channels should not be played back on the spatial master, like hearing/visually impaired tracks.
    bool Muted;

    /// Standard channel constructor.
    /// \param y Horizontal axis angle
    /// \param name Channel name
    /// \param lfe True if the channel is used for Low Frequency Effects
    /// \param muted Mute status
    ChannelPrototype(float y, const std::string& name, bool lfe = false, bool muted = false);

    /// Spatial channel constructor.
    /// \param y Horizontal axis angle
    /// \param x Vertical axis angle
    /// \param name Channel name
    ChannelPrototype(float y, float x, const std::string& name);

    /// Converts a standard channel shorthand to a ReferenceChannel.
    static ReferenceChannel FromStandardName(const std::string& name);

    /// Gets an industry standard channel matrix for a given channel count (home standard).
    /// \remarks If the channel count is larger than the largest supported layout, it will be filled with ReferenceChannel::Unknown.
    static std::vector<ReferenceChannel> GetStandardMatrix(int count);

    /// Gets an industry standard channel matrix for a given channel count.
    /// \remarks If the channel count is larger than the largest supported layout, it will be filled with ReferenceChannel::Unknown.
    static std::vector<ReferenceChannel> GetIndustryStandardMatrix(int count);

    /// Get a channel's ChannelPrototype of the home standard layout with a given number of channels.
    static ChannelPrototype Get(int channel, int channels);

    /// Convert a mapping of ReferenceChannels to ChannelPrototypes.
    static std::vector<ChannelPrototype> Get(const std::vector<ReferenceChannel>& source);

    /// Possible channels to use in layouts.
    static const ChannelPrototype FrontLeft;
    static const ChannelPrototype FrontRight;
    static const ChannelPrototype FrontCenter;
    static const ChannelPrototype ScreenLFE;
    static const ChannelPrototype RearLeft;
    static const ChannelPrototype RearRight;
    static const ChannelPrototype SideLeft;
    static const ChannelPrototype SideRight;
    static const ChannelPrototype FrontLeftCenter;
    static const ChannelPrototype FrontRightCenter;
    static const ChannelPrototype HearingImpaired;
    static const ChannelPrototype VisuallyImpaired;
    static const ChannelPrototype Unused;
    static const ChannelPrototype MotionData;
    static const ChannelPrototype ExternalData;
    static const ChannelPrototype TopFrontLeft;
    static const ChannelPrototype TopFrontRight;
    static const ChannelPrototype TopSideLeft;
    static const ChannelPrototype TopSideRight;
    static const ChannelPrototype SignLanguage;
    static const ChannelPrototype BottomSurround;
    static const ChannelPrototype TopFrontCenter;
    static const ChannelPrototype GodsVoice;
    static const ChannelPrototype RearCenter;
    static const ChannelPrototype WideLeft;
    static const ChannelPrototype WideRight;
    static const ChannelPrototype TopRearLeft;
    static const ChannelPrototype TopRearRight;
    static const ChannelPrototype TopRearCenter;

    /// Converts the ReferenceChannel values to a ChannelPrototype.
    static const std::vector<ChannelPrototype> Mapping;
};

#endif // CHANNELPROTOTYPE_H
