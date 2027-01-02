#ifndef REFERENCECHANNEL_H
#define REFERENCECHANNEL_H

/// \brief Possible channels in channel-based legacy systems.
/// \remarks The standard 7.1 layout is the first 8 entries.
enum class ReferenceChannel {
    FrontLeft,
    FrontRight,
    FrontCenter,
    ScreenLFE,
    RearLeft,
    RearRight,
    SideLeft,
    SideRight,
    FrontLeftCenter,
    FrontRightCenter,
    HearingImpaired,
    VisuallyImpaired,
    Unknown,
    MotionData,
    ExternalData,
    TopFrontLeft,
    TopFrontRight,
    TopSideLeft,
    TopSideRight,
    SignLanguage,
    BottomSurround,
    TopFrontCenter,
    GodsVoice,
    RearCenter,
    WideLeft,
    WideRight,
    TopRearLeft,
    TopRearRight,
    TopRearCenter
};

#endif // REFERENCECHANNEL_H
