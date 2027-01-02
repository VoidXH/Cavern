#ifndef CONVOLUTIONENTRY_H
#define CONVOLUTIONENTRY_H

#include <istream>
#include <ostream>
#include <vector>

#include "../../../export.h"
#include "cbfEntry.h"

/// \brief Convolution filter in a ConvolutionBoxFormatConfigurationFile.
class DLL_EXPORT ConvolutionEntry : public CBFEntry {
public:
    /// Channel affected by this filter.
    int Channel;

    /// Convolution filter samples.
    std::vector<float> Filter;

    /// Convolution filter in a ConvolutionBoxFormatConfigurationFile.
    /// \param channel Channel affected by this filter
    /// \param filter Convolution filter samples
    ConvolutionEntry(int channel, const std::vector<float>& filter);

    /// Convolution filter from a ConvolutionBoxFormatConfigurationFile stream.
    explicit ConvolutionEntry(std::istream& stream);

    void Write(std::ostream& target) override;
};

#ifdef __cplusplus
extern "C" {
#endif

/// Create a convolution entry for a channel.
/// \param channel The channel affected by this filter.
/// \param filter The convolution filter samples.
/// \param length The number of samples in \p filter.
ConvolutionEntry* DLL_EXPORT ConvolutionEntry_Create(int channel, const float* filter, int length);
/// Get the channel affected by a convolution entry.
int DLL_EXPORT ConvolutionEntry_GetChannel(ConvolutionEntry* entry);
/// Get the number of samples in a convolution entry's filter.
int DLL_EXPORT ConvolutionEntry_GetFilterLength(ConvolutionEntry* entry);
/// Fill an array with a convolution entry's filter samples.
void DLL_EXPORT ConvolutionEntry_GetFilter(ConvolutionEntry* entry, float* filter);

#ifdef __cplusplus
}
#endif

#endif // CONVOLUTIONENTRY_H
