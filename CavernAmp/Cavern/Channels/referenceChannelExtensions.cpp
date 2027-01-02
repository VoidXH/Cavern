#include "referenceChannelExtensions.h"

namespace {
    /// Full C#-style names of the channels, indexed by ReferenceChannel values.
    const char* const channelNames[] = {
        "FrontLeft", "FrontRight", "FrontCenter", "ScreenLFE", "RearLeft", "RearRight", "SideLeft", "SideRight",
        "FrontLeftCenter", "FrontRightCenter", "HearingImpaired", "VisuallyImpaired", "Unknown", "MotionData", "ExternalData",
        "TopFrontLeft", "TopFrontRight", "TopSideLeft", "TopSideRight", "SignLanguage", "BottomSurround", "TopFrontCenter",
        "GodsVoice", "RearCenter", "WideLeft", "WideRight", "TopRearLeft", "TopRearRight", "TopRearCenter"
    };
}

std::string ReferenceChannelExtensions::GetName(ReferenceChannel channel) {
    return std::string(channelNames[(int)channel]);
}

std::string ReferenceChannelExtensions::GetShortName(ReferenceChannel channel) {
    std::string result;
    std::string source = GetName(channel);
    // ScreenLFE skips the "Screen" prefix to keep only "LFE"
    for (size_t i = channel == ReferenceChannel::ScreenLFE ? 6 : 0; i < source.length(); i++) {
        if ('A' <= source[i] && source[i] <= 'Z') {
            result += source[i];
        }
    }
    return result;
}
