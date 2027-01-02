#ifndef OUTPUTCHANNEL_H
#define OUTPUTCHANNEL_H

#include <string>

#include "../../export.h"
#include "endpointFilter.h"
#include "inputChannel.h"

/// \brief Marks an output channel on a parsed ConfigurationFile graph.
/// \remarks This filter is part of the Cavern.QuickEQ.Format library and is not available in the Cavern library's Filters namespace,
/// because it shall only be created by ConfigurationFiles.
class DLL_EXPORT OutputChannel : public EndpointFilter {
public:
    /// Marks an output channel on a parsed ConfigurationFile graph.
    /// \param channel The channel for which this filter marks the end of the filter pipeline
    OutputChannel(ReferenceChannel channel);

    /// Marks an output channel on a parsed ConfigurationFile graph.
    /// \param channel The channel for which this filter marks the end of the filter pipeline
    OutputChannel(const std::string& channel);

    /// Create the corresponding OutputChannel for an input.
    /// \param input The input channel to mirror
    OutputChannel(InputChannel* input);

    Filter* Clone() const override;

private:
    /// Kind of this endpoint.
    static const std::string kind;
};

#ifdef __cplusplus
extern "C" {
#endif

/// Marks an output channel on a parsed ConfigurationFile graph.
Filter* DLL_EXPORT OutputChannel_CreateByName(const char* channel);
/// Marks an output channel on a parsed ConfigurationFile graph.
Filter* DLL_EXPORT OutputChannel_CreateByChannel(int channel);
/// Free up a filter's memory.
void DLL_EXPORT OutputChannel_Dispose(Filter* instance);

#ifdef __cplusplus
}
#endif

#endif // OUTPUTCHANNEL_H
