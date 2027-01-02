#include <algorithm>

#include "channelPrototype.h"
#include "referenceChannelExtensions.h"

using namespace std;

ChannelPrototype::ChannelPrototype(float y, const string& name, bool lfe, bool muted) {
    X = 0;
    Y = y;
    Name = name;
    LFE = lfe;
    Muted = muted;
}

ChannelPrototype::ChannelPrototype(float y, float x, const string& name) {
    Y = y;
    X = x;
    Name = name;
    LFE = Muted = false;
}

// Possible channels to use in layouts.
const ChannelPrototype ChannelPrototype::FrontLeft(-30, "Front left");
const ChannelPrototype ChannelPrototype::FrontRight(30, "Front right");
const ChannelPrototype ChannelPrototype::FrontCenter(0, "Front center", false, false);
const ChannelPrototype ChannelPrototype::ScreenLFE(0, "Low frequency effects", true);
const ChannelPrototype ChannelPrototype::RearLeft(-150, "Rear left", false, false);
const ChannelPrototype ChannelPrototype::RearRight(150, "Rear right", false, false);
const ChannelPrototype ChannelPrototype::SideLeft(-110, "Side left", false, false);
const ChannelPrototype ChannelPrototype::SideRight(110, "Side right", false, false);
const ChannelPrototype ChannelPrototype::FrontLeftCenter(-15, "Front left center");
const ChannelPrototype ChannelPrototype::FrontRightCenter(15, "Front right center");
const ChannelPrototype ChannelPrototype::HearingImpaired(0, "Hearing impaired", false, true);
const ChannelPrototype ChannelPrototype::VisuallyImpaired(0, "Visually impaired narrative", false, true);
const ChannelPrototype ChannelPrototype::Unused(0, "Unused", false, true);
const ChannelPrototype ChannelPrototype::MotionData(0, "Motion data sync", false, true);
const ChannelPrototype ChannelPrototype::ExternalData(0, "External sync signal", false, true);
const ChannelPrototype ChannelPrototype::TopFrontLeft(-70, -45, "Top front left");
const ChannelPrototype ChannelPrototype::TopFrontRight(70, -45, "Top front right");
const ChannelPrototype ChannelPrototype::TopSideLeft(-110, -45, "Top side left");
const ChannelPrototype ChannelPrototype::TopSideRight(110, -45, "Top side right");
const ChannelPrototype ChannelPrototype::SignLanguage(0, "Sign language video", false, true);
const ChannelPrototype ChannelPrototype::BottomSurround(0, 90, "Bottom surround");
const ChannelPrototype ChannelPrototype::TopFrontCenter(0, -45, "Top front center");
const ChannelPrototype ChannelPrototype::GodsVoice(0, -90, "God's voice");
const ChannelPrototype ChannelPrototype::RearCenter(180, "Rear center");
const ChannelPrototype ChannelPrototype::WideLeft(-70, "Wide left");
const ChannelPrototype ChannelPrototype::WideRight(70, "Wide right");
const ChannelPrototype ChannelPrototype::TopRearLeft(-150, -45, "Top rear left");
const ChannelPrototype ChannelPrototype::TopRearRight(150, -45, "Top rear right");
const ChannelPrototype ChannelPrototype::TopRearCenter(180, -45, "Top rear center");

/// Converts the ReferenceChannel values to a ChannelPrototype.
const vector<ChannelPrototype> ChannelPrototype::Mapping = {
    FrontLeft, FrontRight, FrontCenter, ScreenLFE, RearLeft, RearRight, SideLeft, SideRight,
    FrontLeftCenter, FrontRightCenter, HearingImpaired, VisuallyImpaired, Unused, MotionData, ExternalData,
    TopFrontLeft, TopFrontRight, TopSideLeft, TopSideRight, SignLanguage, BottomSurround, TopFrontCenter,
    GodsVoice, RearCenter, WideLeft, WideRight, TopRearLeft, TopRearRight, TopRearCenter
};

namespace {
    using RC = ReferenceChannel;

    // Standard channel order layouts, indexed by channel count where the name suggests.
    const vector<RC> ref100 = { RC::FrontCenter };
    const vector<RC> ref200 = { RC::FrontLeft, RC::FrontRight };
    const vector<RC> ref300 = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter };
    const vector<RC> ref400 = { RC::FrontLeft, RC::FrontRight, RC::SideLeft, RC::SideRight };
    const vector<RC> ref500 = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::SideLeft, RC::SideRight };
    const vector<RC> ref510 = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::ScreenLFE, RC::SideLeft, RC::SideRight };
    const vector<RC> ref700 = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::RearLeft, RC::RearRight, RC::SideLeft, RC::SideRight };
    const vector<RC> ref710 = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::ScreenLFE, RC::RearLeft, RC::RearRight, RC::SideLeft, RC::SideRight };
    const vector<RC> ref702 = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::RearLeft, RC::RearRight, RC::SideLeft, RC::SideRight, RC::TopFrontLeft, RC::TopFrontRight };
    const vector<RC> ref712 = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::ScreenLFE, RC::RearLeft, RC::RearRight, RC::SideLeft, RC::SideRight, RC::TopFrontLeft, RC::TopFrontRight };
    const vector<RC> ref704 = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::RearLeft, RC::RearRight, RC::SideLeft, RC::SideRight, RC::TopFrontLeft, RC::TopFrontRight, RC::TopRearLeft, RC::TopRearRight };
    const vector<RC> ref714 = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::ScreenLFE, RC::RearLeft, RC::RearRight, RC::SideLeft, RC::SideRight, RC::TopFrontLeft, RC::TopFrontRight, RC::TopRearLeft, RC::TopRearRight };
    const vector<RC> wav706 = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::RearLeft, RC::RearRight, RC::SideLeft, RC::SideRight, RC::TopFrontLeft, RC::TopFrontCenter, RC::TopFrontRight, RC::TopRearLeft, RC::TopRearCenter, RC::TopRearRight };
    const vector<RC> wav716 = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::ScreenLFE, RC::RearLeft, RC::RearRight, RC::SideLeft, RC::SideRight, RC::TopFrontLeft, RC::TopFrontCenter, RC::TopFrontRight, RC::TopRearLeft, RC::TopRearCenter, RC::TopRearRight };
    const vector<RC> wav906 = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::RearLeft, RC::RearRight, RC::SideLeft, RC::SideRight, RC::WideLeft, RC::WideRight, RC::TopFrontLeft, RC::TopFrontCenter, RC::TopFrontRight, RC::TopRearLeft, RC::TopRearCenter, RC::TopRearRight };
    const vector<RC> wav916 = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::ScreenLFE, RC::RearLeft, RC::RearRight, RC::SideLeft, RC::SideRight, RC::TopFrontLeft, RC::TopFrontCenter, RC::TopFrontRight, RC::TopRearLeft, RC::TopRearCenter, RC::TopRearRight };

    const vector<RC> ref810 = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::ScreenLFE, RC::RearLeft, RC::RearRight, RC::SideLeft, RC::SideRight, RC::RearCenter };
    const vector<RC> ref712_1 = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::ScreenLFE, RC::RearLeft, RC::RearRight, RC::SideLeft, RC::SideRight, RC::TopFrontLeft, RC::TopFrontRight, RC::BottomSurround };
    const vector<RC> ref111 = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::ScreenLFE, RC::SideLeft, RC::SideRight, RC::TopFrontLeft, RC::TopFrontRight, RC::TopFrontCenter, RC::GodsVoice, RC::TopSideLeft, RC::TopSideRight };
    const vector<RC> ref121 = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::ScreenLFE, RC::RearLeft, RC::RearRight, RC::TopFrontCenter, RC::SideLeft, RC::SideRight, RC::TopFrontLeft, RC::TopFrontRight, RC::TopSideLeft, RC::TopSideRight };
    const vector<RC> ref111Plus = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::ScreenLFE, RC::SideLeft, RC::SideRight, RC::TopFrontLeft, RC::TopFrontRight, RC::TopFrontCenter, RC::GodsVoice, RC::TopSideLeft, RC::TopSideRight, RC::MotionData, RC::ExternalData };
    const vector<RC> refCavern = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::ScreenLFE, RC::SideLeft, RC::SideRight, RC::HearingImpaired, RC::VisuallyImpaired, RC::TopFrontLeft, RC::TopFrontRight, RC::RearLeft, RC::RearRight, RC::MotionData, RC::ExternalData, RC::SignLanguage };
    const vector<RC> refCavernXL = { RC::FrontLeft, RC::FrontRight, RC::FrontCenter, RC::ScreenLFE, RC::SideLeft, RC::SideRight, RC::HearingImpaired, RC::VisuallyImpaired, RC::TopFrontLeft, RC::TopFrontRight, RC::RearLeft, RC::RearRight, RC::MotionData, RC::ExternalData, RC::SignLanguage, RC::BottomSurround };

    /// Industry standard channel orders for each input channel count (home standard).
    const vector<vector<RC>> HomeStandardMatrix = {
        {}, ref100, ref200, ref300, ref400, ref500, ref510, ref700, ref710,
        ref702, ref712, ref704, ref714, wav706, wav716, wav906, wav916
    };

    /// Industry standard channel orders for each input channel count (DCP standard).
    const vector<vector<RC>> IndustryStandardMatrix = {
        {}, ref100, ref200, ref300, ref400, ref500, ref510, ref700, ref710,
        ref810, ref712, ref712_1, ref111, ref121, ref111Plus, refCavern, refCavernXL
    };

    /// Semi-standard (Equalizer APO, DCI, etc.) channel names.
    const char* const frontLeftMark = "L",
        *const frontLeftMarkFull = "FL",
        *const frontRightMark = "R",
        *const frontRightMarkFull = "FR",
        *const frontCenterMark = "C",
        *const frontCenterMarkFull = "FC",
        *const screenLFEMark = "LFE",
        *const subwooferMark = "SUB",
        *const rearLeftMark = "RL",
        *const rearLeftMarkDCI = "Lrs",
        *const rearRightMark = "RR",
        *const rearRightMarkDCI = "Rrs",
        *const sideLeftMark = "SL",
        *const sideLeftMarkDCI = "Lss",
        *const sideRightMark = "SR",
        *const sideRightMarkDCI = "Rss",
        *const topSideLeftMarkDCI = "Lts",
        *const topSideRightMarkDCI = "Rts";

    vector<ReferenceChannel> ComputeStandardMatrix(const vector<vector<ReferenceChannel>>& database, int count) {
        int subcount = min(count, (int)database.size() - 1);
        vector<ReferenceChannel> matrix = database[subcount];
        if (subcount != count) {
            matrix.resize(count);
            for (int i = subcount; i < count; i++) {
                matrix[i] = ReferenceChannel::Unknown;
            }
        }
        return matrix;
    }
}

ReferenceChannel ChannelPrototype::FromStandardName(const string& name) {
    if (name == frontLeftMark || name == frontLeftMarkFull) {
        return ReferenceChannel::FrontLeft;
    } else if (name == frontRightMark || name == frontRightMarkFull) {
        return ReferenceChannel::FrontRight;
    } else if (name == frontCenterMark || name == frontCenterMarkFull) {
        return ReferenceChannel::FrontCenter;
    } else if (name == screenLFEMark || name == subwooferMark) {
        return ReferenceChannel::ScreenLFE;
    } else if (name == rearLeftMark || name == rearLeftMarkDCI) {
        return ReferenceChannel::RearLeft;
    } else if (name == rearRightMark || name == rearRightMarkDCI) {
        return ReferenceChannel::RearRight;
    } else if (name == sideLeftMark || name == sideLeftMarkDCI) {
        return ReferenceChannel::SideLeft;
    } else if (name == sideRightMark || name == sideRightMarkDCI) {
        return ReferenceChannel::SideRight;
    } else if (name == topSideLeftMarkDCI) {
        return ReferenceChannel::TopSideLeft;
    } else if (name == topSideRightMarkDCI) {
        return ReferenceChannel::TopSideRight;
    } else {
        return ReferenceChannel::Unknown;
    }
}

vector<ReferenceChannel> ChannelPrototype::GetStandardMatrix(int count) {
    return ComputeStandardMatrix(HomeStandardMatrix, count);
}

vector<ReferenceChannel> ChannelPrototype::GetIndustryStandardMatrix(int count) {
    return ComputeStandardMatrix(IndustryStandardMatrix, count);
}

ChannelPrototype ChannelPrototype::Get(int channel, int channels) {
    int prototypeID = (int)GetStandardMatrix(channels)[channel];
    return Mapping[prototypeID];
}

vector<ChannelPrototype> ChannelPrototype::Get(const vector<ReferenceChannel>& source) {
    vector<ChannelPrototype> result;
    result.reserve(source.size());
    for (size_t i = 0; i < source.size(); i++) {
        result.push_back(Mapping[(int)source[i]]);
    }
    return result;
}
