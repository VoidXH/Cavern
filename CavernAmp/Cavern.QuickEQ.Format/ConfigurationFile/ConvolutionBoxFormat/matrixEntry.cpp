#include <algorithm>
#include <sstream>

#include "../../../Cavern.Format/Utilities/streamExtensions.h"
#include "matrixEntry.h"

MatrixEntry::MatrixEntry() {}

MatrixEntry::MatrixEntry(std::istream& stream) {
    int count = StreamExtensions::ReadInt32(stream);
    for (int i = 0; i < count; i++) {
        MatrixMix mix;
        mix.source = StreamExtensions::ReadInt32(stream);
        int targetCount = StreamExtensions::ReadInt32(stream);
        mix.targets.resize(targetCount);
        for (int target = 0; target < targetCount; target++) {
            mix.targets[target] = StreamExtensions::ReadInt32(stream);
        }
        mixes.push_back(mix);
    }
}

void MatrixEntry::Expand(int sourceChannel, const std::vector<int>& targetChannels) {
    MatrixMix mix;
    mix.source = sourceChannel;
    mix.targets = targetChannels;
    mixes.push_back(mix);
}

void MatrixEntry::Expand(const std::vector<int>& sourceChannels, const std::vector<int>& targetChannels) {
    for (size_t i = 0; i < sourceChannels.size(); i++) {
        MatrixMix mix;
        mix.source = sourceChannels[i];
        mix.targets = targetChannels;
        mixes.push_back(mix);
    }
}

void MatrixEntry::Write(std::ostream& target) {
    Cleanup();
    StreamExtensions::WriteByte(target, 0);
    int count = (int)mixes.size();
    StreamExtensions::WriteAny(target, count);
    for (int i = 0; i < count; i++) {
        StreamExtensions::WriteAny(target, mixes[i].source);
        const std::vector<int>& targets = mixes[i].targets;
        StreamExtensions::WriteAny(target, (int)targets.size());
        for (size_t j = 0; j < targets.size(); j++) {
            StreamExtensions::WriteAny(target, targets[j]);
        }
    }
}

std::string MatrixEntry::ToString() {
    std::ostringstream result;
    for (size_t i = 0; i < mixes.size(); i++) {
        if (i > 0) {
            result << ", ";
        }
        result << mixes[i].source << " -> [";
        for (size_t j = 0; j < mixes[i].targets.size(); j++) {
            if (j > 0) {
                result << ", ";
            }
            result << mixes[i].targets[j];
        }
        result << "]";
    }
    return result.str();
}

void MatrixEntry::Cleanup() {
    std::vector<int> toRemove;
    for (int i = 0, c = (int)mixes.size(); i < c; i++) {
        int source = mixes[i].source;
        std::vector<int>& targets = mixes[i].targets;
        if (targets.size() == 0) {
            toRemove.push_back(i);
            continue;
        }

        for (size_t target = 0; target < targets.size(); target++) {
            for (int j = i + 1; j < c; j++) {
                if (std::find(toRemove.begin(), toRemove.end(), j) != toRemove.end()) {
                    continue;
                }
                int source2 = mixes[j].source;
                std::vector<int>& targets2 = mixes[j].targets;
                for (size_t target2 = 0; target2 < targets2.size(); target2++) {
                    if (source == source2 && targets[target] == targets2[target2]) {
                        if (targets2.size() == 1) {
                            toRemove.push_back(j);
                        } else {
                            targets2[target2] = targets2.back();
                        }
                    }
                }
            }
        }
    }

    std::sort(toRemove.begin(), toRemove.end());
    for (int i = (int)toRemove.size() - 1; i >= 0; i--) {
        mixes.erase(mixes.begin() + toRemove[i]);
    }
}

MatrixEntry* DLL_EXPORT MatrixEntry_Create() {
    return new MatrixEntry();
}

int DLL_EXPORT MatrixEntry_GetMixCount(MatrixEntry* entry) {
    return (int)entry->GetMixes().size();
}

int DLL_EXPORT MatrixEntry_GetMixSource(MatrixEntry* entry, int index) {
    return entry->GetMixes()[index].source;
}

int DLL_EXPORT MatrixEntry_GetMixTargetCount(MatrixEntry* entry, int index) {
    return (int)entry->GetMixes()[index].targets.size();
}

void DLL_EXPORT MatrixEntry_GetMixTargets(MatrixEntry* entry, int index, int* targets) {
    const std::vector<int>& source = entry->GetMixes()[index].targets;
    for (size_t i = 0; i < source.size(); i++) {
        targets[i] = source[i];
    }
}

void DLL_EXPORT MatrixEntry_Expand(MatrixEntry* entry, const int* sources, int sourceCount, const int* targets, int targetCount) {
    std::vector<int> sourceList(sources, sources + sourceCount);
    std::vector<int> targetList(targets, targets + targetCount);
    entry->Expand(sourceList, targetList);
}
