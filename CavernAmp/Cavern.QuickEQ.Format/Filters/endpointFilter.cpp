#include "endpointFilter.h"

EndpointFilter::EndpointFilter(ReferenceChannel channel, const std::string& kind) : BypassFilter(ReferenceChannelExtensions::GetShortName(channel) + " " + kind) {
    Channel = channel;
    ChannelName = ReferenceChannelExtensions::GetShortName(channel);
}

EndpointFilter::EndpointFilter(const std::string& channel, const std::string& kind) : BypassFilter(ParseName(channel) + " " + kind) {
    Channel = ChannelPrototype::FromStandardName(channel);
    ChannelName = ParseName(channel);
}

std::string EndpointFilter::ParseName(const std::string& channel) {
    ReferenceChannel standard = ChannelPrototype::FromStandardName(channel);
    if (standard != ReferenceChannel::Unknown) {
        return ReferenceChannelExtensions::GetShortName(standard);
    } else {
        return channel;
    }
}
