#ifndef INPUTCHANNEL_H
#define INPUTCHANNEL_H

#include <string>

#include "../../export.h"
#include "endpointFilter.h"

/// \brief Marks an input channel on a parsed ConfigurationFile graph.
/// \remarks This filter is part of the Cavern.QuickEQ.Format library and is not available in the Cavern library's Filters namespace,
/// because it shall only be created by ConfigurationFiles.
class DLL_EXPORT InputChannel : public EndpointFilter {
public:
    /// Marks an input channel on a parsed ConfigurationFile graph.
    /// \param channel The channel for which this filter marks the beginning of the filter pipeline
    InputChannel(ReferenceChannel channel);

    /// Marks an input channel on a parsed ConfigurationFile graph.
    /// \param channel The channel for which this filter marks the beginning of the filter pipeline
    InputChannel(const std::string& channel);

    Filter* Clone() const override;

private:
    /// Kind of this endpoint.
    static const std::string kind;
};

#ifdef __cplusplus
extern "C" {
#endif

/// Marks an input channel on a parsed ConfigurationFile graph.
Filter* DLL_EXPORT InputChannel_CreateByName(const char* channel);
/// Marks an input channel on a parsed ConfigurationFile graph.
Filter* DLL_EXPORT InputChannel_CreateByChannel(int channel);
/// Free up a filter's memory.
void DLL_EXPORT InputChannel_Dispose(Filter* instance);

#ifdef __cplusplus
}
#endif

#endif // INPUTCHANNEL_H
