#ifndef REFERENCECHANNELEXTENSIONS_H
#define REFERENCECHANNELEXTENSIONS_H

#include <string>

#include "../../export.h"
#include "referenceChannel.h"

/// \brief Extension functions for ReferenceChannel.
class DLL_EXPORT ReferenceChannelExtensions {
public:
    /// Get the C#-style name of a channel (equivalent of the C# enum ToString).
    static std::string GetName(ReferenceChannel channel);

    /// Get the channel's shorthand name, like the uppercase initials of its name.
    static std::string GetShortName(ReferenceChannel channel);
};

#endif // REFERENCECHANNELEXTENSIONS_H
