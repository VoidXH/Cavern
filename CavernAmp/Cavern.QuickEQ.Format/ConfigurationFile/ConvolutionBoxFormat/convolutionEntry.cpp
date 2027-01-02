#include "../../../Cavern.Format/Utilities/streamExtensions.h"
#include "convolutionEntry.h"

ConvolutionEntry::ConvolutionEntry(int channel, const std::vector<float>& filter) {
    Channel = channel;
    Filter = filter;
}

ConvolutionEntry::ConvolutionEntry(std::istream& stream) {
    Channel = StreamExtensions::ReadInt32(stream);
    int length = StreamExtensions::ReadInt32(stream);
    Filter.resize(length);
    for (int i = 0; i < length; i++) {
        Filter[i] = StreamExtensions::ReadSingle(stream);
    }
}

void ConvolutionEntry::Write(std::ostream& target) {
    StreamExtensions::WriteByte(target, 1);
    StreamExtensions::WriteAny(target, Channel);
    StreamExtensions::WriteAny(target, (int)Filter.size());
    for (size_t i = 0; i < Filter.size(); i++) {
        StreamExtensions::WriteAny(target, Filter[i]);
    }
}

ConvolutionEntry* DLL_EXPORT ConvolutionEntry_Create(int channel, const float* filter, int length) {
    return new ConvolutionEntry(channel, std::vector<float>(filter, filter + length));
}

int DLL_EXPORT ConvolutionEntry_GetChannel(ConvolutionEntry* entry) {
    return entry->Channel;
}

int DLL_EXPORT ConvolutionEntry_GetFilterLength(ConvolutionEntry* entry) {
    return (int)entry->Filter.size();
}

void DLL_EXPORT ConvolutionEntry_GetFilter(ConvolutionEntry* entry, float* filter) {
    for (size_t i = 0; i < entry->Filter.size(); i++) {
        filter[i] = entry->Filter[i];
    }
}
