#ifndef MATRIXENTRY_H
#define MATRIXENTRY_H

#include <istream>
#include <ostream>
#include <string>
#include <vector>

#include "../../../export.h"
#include "cbfEntry.h"

/// \brief A single source channel mixed to any number of target channels.
struct MatrixMix {
    /// The source channel index.
    int source;
    /// The target channel indices.
    std::vector<int> targets;
};

/// \brief A mixing filter in a ConvolutionBoxFormatConfigurationFile.
class DLL_EXPORT MatrixEntry : public CBFEntry {
public:
    /// Which channels to mix to which other. When multiple sources mix to the same target, the signals shall be merged.
    const std::vector<MatrixMix>& GetMixes() const { return mixes; }

    /// A mixing filter in a ConvolutionBoxFormatConfigurationFile.
    MatrixEntry();

    /// A mixing filter from a ConvolutionBoxFormatConfigurationFile stream.
    explicit MatrixEntry(std::istream& stream);

    /// Add a new entry to this mixing table of 1 channel being mixed to any number of channels.
    void Expand(int sourceChannel, const std::vector<int>& targetChannels);

    /// Add a new entry to this mixing table of many channels all being mixed to any number of channels.
    void Expand(const std::vector<int>& sourceChannels, const std::vector<int>& targetChannels);

    void Write(std::ostream& target) override;

    /// A human-readable representation of the mixing table.
    std::string ToString();

private:
    /// Which channels to mix to which other.
    std::vector<MatrixMix> mixes;

    /// Remove duplications of the same operation if present.
    void Cleanup();
};

#ifdef __cplusplus
extern "C" {
#endif

/// Create an empty matrix entry.
MatrixEntry* DLL_EXPORT MatrixEntry_Create();
/// Get the number of mixes in a matrix entry.
int DLL_EXPORT MatrixEntry_GetMixCount(MatrixEntry* entry);
/// Get the source channel of a mix.
int DLL_EXPORT MatrixEntry_GetMixSource(MatrixEntry* entry, int index);
/// Get the number of target channels of a mix.
int DLL_EXPORT MatrixEntry_GetMixTargetCount(MatrixEntry* entry, int index);
/// Fill an array with the target channels of a mix.
void DLL_EXPORT MatrixEntry_GetMixTargets(MatrixEntry* entry, int index, int* targets);
/// Add mixes of many source channels all being mixed to the same target channels.
void DLL_EXPORT MatrixEntry_Expand(MatrixEntry* entry, const int* sources, int sourceCount, const int* targets, int targetCount);

#ifdef __cplusplus
}
#endif

#endif // MATRIXENTRY_H
