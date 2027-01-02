#include "outputChannel.h"

const std::string OutputChannel::kind = "output";

OutputChannel::OutputChannel(ReferenceChannel channel) : EndpointFilter(channel, kind) { }

OutputChannel::OutputChannel(const std::string& channel) : EndpointFilter(channel, kind) { }

OutputChannel::OutputChannel(InputChannel* input) : EndpointFilter(input->ChannelName, kind) {
    Channel = input->Channel;
}

Filter* OutputChannel::Clone() const {
    return Channel != ReferenceChannel::Unknown ? new OutputChannel(Channel) : new OutputChannel(ChannelName);
}

Filter* DLL_EXPORT OutputChannel_CreateByName(const char* channel) {
    return new OutputChannel(channel != nullptr ? std::string(channel) : std::string());
}

Filter* DLL_EXPORT OutputChannel_CreateByChannel(int channel) {
    return new OutputChannel((ReferenceChannel)channel);
}

void DLL_EXPORT OutputChannel_Dispose(Filter* instance) {
    delete instance;
}
