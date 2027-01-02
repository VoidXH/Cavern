#include "inputChannel.h"

const std::string InputChannel::kind = "input";

InputChannel::InputChannel(ReferenceChannel channel) : EndpointFilter(channel, kind) { }

InputChannel::InputChannel(const std::string& channel) : EndpointFilter(channel, kind) { }

Filter* InputChannel::Clone() const {
    return Channel != ReferenceChannel::Unknown ? new InputChannel(Channel) : new InputChannel(ChannelName);
}

Filter* DLL_EXPORT InputChannel_CreateByName(const char* channel) {
    return new InputChannel(channel != nullptr ? std::string(channel) : std::string());
}

Filter* DLL_EXPORT InputChannel_CreateByChannel(int channel) {
    return new InputChannel((ReferenceChannel)channel);
}

void DLL_EXPORT InputChannel_Dispose(Filter* instance) {
    delete instance;
}
