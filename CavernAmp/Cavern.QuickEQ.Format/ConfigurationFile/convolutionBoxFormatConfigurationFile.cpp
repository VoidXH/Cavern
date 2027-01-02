#include <algorithm>
#include <fstream>
#include <unordered_map>
#include <unordered_set>
#include <utility>

#include "../../Cavern/Filters/convolver.h"
#include "../../Cavern/Filters/fastConvolver.h"
#include "../Filters/inputChannel.h"
#include "../Filters/outputChannel.h"
#include "../../Cavern/Filters/Utilities/filterGraphNodeUtils.h"
#include "../../Cavern.Format/Exceptions/syncException.h"
#include "../FilterSet/Exceptions/unsupportedFilterException.h"
#include "../../Cavern.Format/Utilities/streamExtensions.h"
#include "ConvolutionBoxFormat/cbfEntry.h"
#include "convolutionBoxFormatConfigurationFile.h"
#include "ConvolutionBoxFormat/convolutionEntry.h"
#include "ConvolutionBoxFormat/matrixEntry.h"

using namespace std;

const int ConvolutionBoxFormatConfigurationFile::syncWord = 0x4D464243;

string ConvolutionBoxFormatConfigurationFile::Extension() {
    return "cbf";
}

namespace {
    /// Get the file name without the directory and the extension, like Path.GetFileNameWithoutExtension.
    string GetFileNameWithoutExtension(const string& path) {
        size_t slash = path.find_last_of("/\\");
        string fileName = slash != string::npos ? path.substr(slash + 1) : path;
        size_t dot = fileName.find_last_of('.');
        if (dot != string::npos && dot > 0) {
            fileName = fileName.substr(0, dot);
        }
        return fileName;
    }
}

ConvolutionBoxFormatConfigurationFile::ConvolutionBoxFormatConfigurationFile(ConfigurationFile* other, int sampleRate)
    : ConvolutionBoxFormatConfigurationFile(other, sampleRate, 65536) {
}

ConvolutionBoxFormatConfigurationFile::ConvolutionBoxFormatConfigurationFile(ConfigurationFile* other, int sampleRate, int convolutionLength)
    : ConfigurationFile(*other) {
    this->sampleRate = sampleRate;
    MergeSplitPoints();
    Optimize();
    FilterGraphNodeUtils::ConvertToConvolution(splitPoints[0].Roots, sampleRate, convolutionLength);
}

ConvolutionBoxFormatConfigurationFile::ConvolutionBoxFormatConfigurationFile(const string& name, int sampleRate, int channelCount)
    : ConfigurationFile(name, channelCount) {
    this->sampleRate = sampleRate;
    FinishEmpty();
}

ConvolutionBoxFormatConfigurationFile::ConvolutionBoxFormatConfigurationFile(const string& name, int sampleRate, const vector<ReferenceChannel>& inputs)
    : ConfigurationFile(name, inputs) {
    this->sampleRate = sampleRate;
    FinishEmpty(inputs);
}

ConvolutionBoxFormatConfigurationFile::ConvolutionBoxFormatConfigurationFile(const string& path)
    : ConfigurationFile(GetFileNameWithoutExtension(path), Parse(path)) {
    // Dirty way of reading the sample rate after parsing
    ifstream stream(path, ios::binary);
    stream.seekg(4);
    sampleRate = StreamExtensions::ReadInt32(stream);
    Optimize();
}

vector<InputChannelEntry> ConvolutionBoxFormatConfigurationFile::Parse(const string& path) {
    ifstream stream(path, ios::binary);
    if (StreamExtensions::ReadInt32(stream) != syncWord) {
        throw SyncException();
    }
    // Sample rate is skipped here; the path constructor re-reads it (C#'s "dirty way").
    StreamExtensions::ReadInt32(stream);
    int entries = StreamExtensions::ReadInt32(stream);

    vector<pair<int, FilterGraphNode*>> inputChannels;
    unordered_map<int, FilterGraphNode*> lastNodes;

    // Get an actual channel's last node
    auto getChannel = [&](int index) -> FilterGraphNode* {
        auto existing = lastNodes.find(index);
        if (existing != lastNodes.end()) {
            return existing->second;
        }
        FilterGraphNode* newChannel = new FilterGraphNode(new InputChannel("CH" + to_string(index + 1)));
        inputChannels.push_back(make_pair(index, newChannel));
        return newChannel;
    };

    for (int i = 0; i < entries; i++) {
        CBFEntry* entry = CBFEntry::Read(stream);
        MatrixEntry* matrix = dynamic_cast<MatrixEntry*>(entry);
        if (matrix != nullptr) {
            unordered_map<int, FilterGraphNode*> createdNodes;
            const vector<MatrixMix>& mixes = matrix->GetMixes();
            for (size_t mix = 0, c = mixes.size(); mix < c; mix++) {
                int source = mixes[mix].source;
                const vector<int>& targets = mixes[mix].targets;
                for (size_t target = 0; target < targets.size(); target++) {
                    FilterGraphNode* sourceNode;
                    auto sourceIt = lastNodes.find(source);
                    if (sourceIt != lastNodes.end()) {
                        sourceNode = sourceIt->second;
                    } else {
                        sourceNode = getChannel(source);
                        lastNodes[source] = sourceNode;
                    }

                    FilterGraphNode* targetNode;
                    auto targetIt = createdNodes.find(targets[target]);
                    if (targetIt != createdNodes.end()) {
                        targetNode = targetIt->second;
                    } else {
                        targetNode = new FilterGraphNode(nullptr);
                        createdNodes[targets[target]] = targetNode;
                    }
                    sourceNode->AddChild(targetNode);
                }
            }
            for (auto& node : createdNodes) {
                lastNodes[node.first] = node.second;
            }
            delete entry;
        } else {
            ConvolutionEntry* convolution = dynamic_cast<ConvolutionEntry*>(entry);
            FilterGraphNode* last;
            auto lastIt = lastNodes.find(convolution->Channel);
            if (lastIt != lastNodes.end()) {
                last = lastIt->second;
            } else {
                last = getChannel(convolution->Channel);
            }
            FastConvolver* filter = new FastConvolver(convolution->Filter.data(), (int)convolution->Filter.size(), 0);
            if (last->pFilter == nullptr) {
                last->pFilter = filter;
            } else {
                lastNodes[convolution->Channel] = last->AddChild(filter);
            }
            delete entry;
        }
    }

    sort(inputChannels.begin(), inputChannels.end(),
         [](const pair<int, FilterGraphNode*>& a, const pair<int, FilterGraphNode*>& b) {
             return a.first < b.first;
         });

    // Map channel indices to their root nodes for creating the output channels
    unordered_map<int, FilterGraphNode*> rootByIndex;
    for (size_t i = 0; i < inputChannels.size(); i++) {
        rootByIndex[inputChannels[i].first] = inputChannels[i].second;
    }

    for (auto& node : lastNodes) {
        if (node.first >= 0) {
            InputChannel* input = dynamic_cast<InputChannel*>(rootByIndex[node.first]->pFilter);
            OutputChannel* outputFilter = new OutputChannel(input);
            FilterGraphNode* value = node.second;
            if (value->pFilter == nullptr && value->GetChildren().size() == 0) { // Only overwrite dead ends with outputs
                value->pFilter = outputFilter;
            } else {
                value->AddChild(outputFilter);
            }
        }
    }

    vector<InputChannelEntry> result;
    result.reserve(inputChannels.size());
    for (size_t i = 0; i < inputChannels.size(); i++) {
        InputChannel* input = dynamic_cast<InputChannel*>(inputChannels[i].second->pFilter);
        result.push_back(InputChannelEntry{ input->Name, inputChannels[i].second });
    }
    return result;
}

void ConvolutionBoxFormatConfigurationFile::Export(const string& path) {
    ValidateForExport();
    vector<ExportOrderEntry> exportOrder = GetExportOrder();
    vector<CBFEntry*> entries;
    for (size_t i = 0; i < exportOrder.size(); i++) {
        int channel = exportOrder[i].channel;
        // Keeping only incoming nodes is a full solution - optimizing for that few bytes of space would be possible if you're bored
        vector<int> parents = GetExportedParents(exportOrder, (int)i);
        if (parents.size() != 0 && !(parents.size() == 1 && parents[0] == channel)) {
            // If there are no parents or the single parent is from the same channel, don't mix
            MatrixEntry* mixer = new MatrixEntry();
            mixer->Expand(parents, vector<int>{ channel });
            entries.push_back(mixer);
        }

        Filter* filter = exportOrder[i].node->pFilter;
        FastConvolver* fastConvolver = dynamic_cast<FastConvolver*>(filter);
        if (fastConvolver != nullptr) {
            int length = fastConvolver->GetLength();
            vector<float> impulse(length >> 1);
            fastConvolver->GetFilter(impulse.data());
            entries.push_back(new ConvolutionEntry(channel, impulse));
        } else {
            Convolver* convolver = dynamic_cast<Convolver*>(filter);
            if (convolver != nullptr) {
                entries.push_back(new ConvolutionEntry(channel, convolver->GetImpulse()));
            }
        }
    }

    ofstream file(path, ios::binary);
    StreamExtensions::WriteAny(file, syncWord);
    StreamExtensions::WriteAny(file, sampleRate);
    int count = (int)entries.size();
    StreamExtensions::WriteAny(file, count);
    for (int i = 0; i < count; i++) {
        entries[i]->Write(file);
        delete entries[i];
    }
}

void ConvolutionBoxFormatConfigurationFile::ValidateForExport() {
    unordered_set<FilterGraphNode*> nodes = FilterGraphNodeUtils::MapGraph(splitPoints[0].Roots);
    for (FilterGraphNode* node : nodes) {
        if (dynamic_cast<BypassFilter*>(node->pFilter) == nullptr &&
            dynamic_cast<Convolver*>(node->pFilter) == nullptr &&
            dynamic_cast<FastConvolver*>(node->pFilter) == nullptr) {
            throw UnsupportedFilterException(node->pFilter);
        }
    }
}
