#ifndef INVALIDEXPORTEXCHANNELEXCEPTION_H
#define INVALIDEXPORTEXCHANNELEXCEPTION_H

#include <stdexcept>
#include <string>
#include <vector>

#include "../../Cavern/Channels/referenceChannel.h"
#include "../../Cavern/Channels/referenceChannelExtensions.h"

/// \brief Tells if some channels are not supported by the export format.
class InvalidExportChannelException : public std::runtime_error {
public:
    /// With CavernFormatGlobal.Unsafe, this limitation can be disabled. Doing that would cause spatial placement issues, but allows export.
    bool Bypassable;

    /// Channels from the operation that are not supported by the export format.
    std::vector<ReferenceChannel> Channels;

    /// Tells if some channels are not supported by the export format.
    InvalidExportChannelException(bool bypassable, const std::vector<ReferenceChannel>& channels) :
        std::runtime_error(BuildMessage(channels)), Bypassable(bypassable), Channels(channels) { }

private:
    /// Build the exception message from the channel list.
    static std::string BuildMessage(const std::vector<ReferenceChannel>& channels) {
        std::string result = "Some channels (";
        for (size_t i = 0; i < channels.size(); i++) {
            if (i > 0) {
                result += ", ";
            }
            result += ReferenceChannelExtensions::GetName(channels[i]);
        }
        result += ") are not supported by the export format.";
        return result;
    }
};

#endif // INVALIDEXPORTEXCHANNELEXCEPTION_H
