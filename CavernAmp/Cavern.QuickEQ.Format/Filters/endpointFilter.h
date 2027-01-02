#ifndef ENDPOINTFILTER_H
#define ENDPOINTFILTER_H

#include <string>

#include "../../export.h"
#include "../../Cavern/Channels/channelPrototype.h"
#include "../../Cavern/Channels/referenceChannel.h"
#include "../../Cavern/Channels/referenceChannelExtensions.h"
#include "../../Cavern/Filters/bypassFilter.h"

/// \brief Handles a channel switching stages (like input and output).
class DLL_EXPORT EndpointFilter : public BypassFilter {
public:
    /// The name of the channel only, without the attached kind (Name contains it to show it on labels).
    std::string ChannelName;

    /// The channel for which this filter marks the beginning of the filter pipeline.
    ReferenceChannel Channel;

    /// Marks an endpoint on a parsed ConfigurationFile graph.
    /// \param channel The channel for which this filter marks the beginning of the filter pipeline
    /// \param kind Type of this endpoint
    EndpointFilter(ReferenceChannel channel, const std::string& kind);

    /// Marks an endpoint on a parsed ConfigurationFile graph.
    /// \param channel The channel for which this filter marks the beginning of the filter pipeline
    /// \param kind Type of this endpoint
    EndpointFilter(const std::string& channel, const std::string& kind);

    bool LinearTimeInvariant() const override { return false; }

protected:
    /// If the channel name is a shorthand for a channel, like an Equalizer APO label, try to get the full channel.
    static std::string ParseName(const std::string& channel);
};

#endif // ENDPOINTFILTER_H
