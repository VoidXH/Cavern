#include <algorithm>
#include <stdexcept>

#include "../../Cavern/Channels/channelPrototype.h"
#include "../../Cavern/Channels/referenceChannelExtensions.h"
#include "../Filters/inputChannel.h"
#include "../Filters/outputChannel.h"
#include "../../Cavern/Filters/Utilities/filterGraphNodeUtils.h"
#include "../../Cavern.Format/Exceptions/invalidChannelException.h"
#include "../../Cavern.Format/Exceptions/invalidExportChannelException.h"
#include "configurationFile.h"
#include "Exceptions/lastSplitPointException.h"

using namespace std;

ConfigurationFile::~ConfigurationFile() {
    for (size_t i = 0; i < InputChannels.size(); i++) {
        delete InputChannels[i].root;
    }
}

void ConfigurationFile::Export(std::ostream&) {
    throw std::logic_error("NotImplementedException");
}

ConfigurationFile::ConfigurationFile(const ConfigurationFile& other) {
    vector<FilterGraphNode*> oldRoots;
    oldRoots.reserve(other.InputChannels.size());
    for (size_t i = 0; i < other.InputChannels.size(); i++) {
        oldRoots.push_back(other.InputChannels[i].root);
    }

    pair<vector<FilterGraphNode*>, unordered_map<FilterGraphNode*, FilterGraphNode*>> copied =
        FilterGraphNodeUtils::DeepCopyWithMapping(oldRoots);
    const unordered_map<FilterGraphNode*, FilterGraphNode*>& mapping = copied.second;

    InputChannels.resize(other.InputChannels.size());
    for (size_t i = 0; i < other.InputChannels.size(); i++) {
        InputChannels[i].name = other.InputChannels[i].name;
        InputChannels[i].root = mapping.at(other.InputChannels[i].root);
    }

    vector<SplitPoint> newSplitPoints;
    newSplitPoints.reserve(other.splitPoints.size());
    for (size_t i = 0; i < other.splitPoints.size(); i++) {
        vector<FilterGraphNode*> newRoots;
        newRoots.reserve(other.splitPoints[i].Roots.size());
        for (size_t j = 0; j < other.splitPoints[i].Roots.size(); j++) {
            newRoots.push_back(mapping.at(other.splitPoints[i].Roots[j]));
        }
        newSplitPoints.push_back(SplitPoint(other.splitPoints[i].Name, newRoots));
    }
    splitPoints = newSplitPoints;
}

ConfigurationFile::ConfigurationFile(SplitPoint splitPoint) {
    SplitPoint clone = splitPoint.Clone();
    InputChannels.resize(clone.Roots.size());
    for (size_t i = 0; i < clone.Roots.size(); i++) {
        InputChannel* input = dynamic_cast<InputChannel*>(clone.Roots[i]->pFilter);
        InputChannels[i].name = ReferenceChannelExtensions::GetShortName(input->Channel);
        InputChannels[i].root = clone.Roots[i];
    }
    splitPoints.push_back(clone);
}

ConfigurationFile::ConfigurationFile(const vector<SplitPoint>& splitPoints) {
    InputChannels.resize(splitPoints[0].Roots.size());
    for (size_t i = 0; i < splitPoints[0].Roots.size(); i++) {
        InputChannel* input = dynamic_cast<InputChannel*>(splitPoints[0].Roots[i]->pFilter);
        InputChannels[i].name = ReferenceChannelExtensions::GetShortName(input->Channel);
        InputChannels[i].root = splitPoints[0].Roots[i];
    }
    this->splitPoints = splitPoints;
}

ConfigurationFile::ConfigurationFile(const string& name, const vector<InputChannelEntry>& inputChannels) {
    InputChannels = inputChannels;
    vector<FilterGraphNode*> roots;
    roots.reserve(InputChannels.size());
    for (size_t i = 0; i < InputChannels.size(); i++) {
        roots.push_back(InputChannels[i].root);
    }
    splitPoints.push_back(SplitPoint(name, roots));
}

ConfigurationFile::ConfigurationFile(const string& name, int channelCount) {
    vector<ReferenceChannel> channels = ChannelPrototype::GetStandardMatrix(channelCount);
    InputChannels.resize(channels.size());
    for (size_t i = 0; i < channels.size(); i++) {
        InputChannels[i].name = ReferenceChannelExtensions::GetShortName(channels[i]);
        InputChannels[i].root = new FilterGraphNode(new InputChannel(channels[i]));
    }
    vector<FilterGraphNode*> roots;
    roots.reserve(InputChannels.size());
    for (size_t i = 0; i < InputChannels.size(); i++) {
        roots.push_back(InputChannels[i].root);
    }
    splitPoints.push_back(SplitPoint(name, roots));
}

ConfigurationFile::ConfigurationFile(const string& name, const vector<ReferenceChannel>& inputs) {
    InputChannels.resize(inputs.size());
    for (size_t i = 0; i < inputs.size(); i++) {
        InputChannels[i].name = ReferenceChannelExtensions::GetShortName(inputs[i]);
        InputChannels[i].root = new FilterGraphNode(new InputChannel(inputs[i]));
    }
    vector<FilterGraphNode*> roots;
    roots.reserve(InputChannels.size());
    for (size_t i = 0; i < InputChannels.size(); i++) {
        roots.push_back(InputChannels[i].root);
    }
    splitPoints.push_back(SplitPoint(name, roots));
}

ConfigurationFile::ConfigurationFile(const string& name, const vector<string>& inputs) {
    InputChannels.resize(inputs.size());
    for (size_t i = 0; i < inputs.size(); i++) {
        InputChannels[i].name = inputs[i];
        InputChannels[i].root = new FilterGraphNode(new InputChannel(inputs[i]));
    }
    vector<FilterGraphNode*> roots;
    roots.reserve(InputChannels.size());
    for (size_t i = 0; i < InputChannels.size(); i++) {
        roots.push_back(InputChannels[i].root);
    }
    splitPoints.push_back(SplitPoint(name, roots));
}

void ConfigurationFile::FinishEmpty() {
    for (size_t i = 0; i < InputChannels.size(); i++) {
        InputChannel* input = dynamic_cast<InputChannel*>(InputChannels[i].root->pFilter);
        InputChannels[i].root->AddChild(new FilterGraphNode(new OutputChannel(input)));
    }
}

void ConfigurationFile::FinishEmpty(const vector<ReferenceChannel>& channels) {
    for (size_t i = 0; i < channels.size(); i++) {
        InputChannels[i].root->AddChild(new FilterGraphNode(new OutputChannel(channels[i])));
    }
}

bool ConfigurationFile::Optimize(FilterGraphNode* node) {
    bool optimized = false;
    if (node->pFilter == nullptr) {
        node->DetachFromGraph();
        optimized = true;
    }

    const vector<FilterGraphNode*>& children = node->GetChildren();
    for (int i = 0, c = (int)children.size(); i < c; i++) {
        if (Optimize(children[i])) {
            optimized = true;
            i--;
        }
    }
    return optimized;
}

void ConfigurationFile::Optimize() {
    for (size_t i = 0; i < InputChannels.size(); i++) {
        const vector<FilterGraphNode*>& children = InputChannels[i].root->GetChildren();
        for (int j = 0, c = (int)children.size(); j < c;) {
            if (!Optimize(children[j])) {
                j++;
            }
        }
    }
}

int ConfigurationFile::GetChannelIndex(EndpointFilter* channel) {
    if (channel->Channel != ReferenceChannel::Unknown) { // Faster if the reference is available
        for (size_t i = 0; i < InputChannels.size(); i++) {
            InputChannel* input = dynamic_cast<InputChannel*>(InputChannels[i].root->pFilter);
            if (input->Channel == channel->Channel) {
                return (int)i;
            }
        }
    } else {
        for (size_t i = 0; i < InputChannels.size(); i++) {
            InputChannel* input = dynamic_cast<InputChannel*>(InputChannels[i].root->pFilter);
            if (input->ChannelName == channel->ChannelName) {
                return (int)i;
            }
        }
    }
    throw invalid_argument("channel");
}

vector<ExportOrderEntry> ConfigurationFile::GetExportOrder() {
    vector<FilterGraphNode*> roots;
    roots.reserve(InputChannels.size());
    for (size_t i = 0; i < InputChannels.size(); i++) {
        roots.push_back(InputChannels[i].root);
    }
    vector<FilterGraphNode*> orderedNodes = FilterGraphNodeUtils::TopologicalSort(roots);
    if (!FilterGraphNodeUtils::IsTopologicalSort(orderedNodes)) {
        throw logic_error("DataMisalignedException");
    }

    vector<ExportOrderEntry> result(orderedNodes.size());
    int lowestChannel = 0;
    for (size_t i = 0; i < orderedNodes.size(); i++) {
        FilterGraphNode* source = orderedNodes[i];
        int channelIndex;
        OutputChannel* output = dynamic_cast<OutputChannel*>(source->pFilter);
        if (source->GetChildren().size() == 0 && output != nullptr) { // Actual exit node, not terminated virtual ch
            channelIndex = GetChannelIndex(output);
        } else if (source->GetParents().size() == 0) { // Entry node
            channelIndex = GetChannelIndex(dynamic_cast<InputChannel*>(source->pFilter));
        } else {
            channelIndex = --lowestChannel;
        }
        result[i].node = source;
        result[i].channel = channelIndex;
    }

    OptimizeChannelUse(result);
    return result;
}

vector<int> ConfigurationFile::GetExportedParentIndices(const vector<ExportOrderEntry>& exportOrder, int index) {
    vector<int> result;
    const vector<FilterGraphNode*>& parents = exportOrder[index].node->GetParents();
    for (size_t i = 0; i < parents.size(); i++) {
        bool found = false;
        for (int j = 0; j < (int)exportOrder.size(); j++) {
            if (exportOrder[j].node == parents[i]) {
                result.push_back(j);
                found = true;
                break;
            }
        }
        if (!found) {
            throw out_of_range("KeyNotFoundException");
        }
    }
    return result;
}

vector<int> ConfigurationFile::GetExportedParents(const vector<ExportOrderEntry>& exportOrder, int index) {
    vector<int> parentIndices = GetExportedParentIndices(exportOrder, index);
    vector<int> result;
    result.reserve(parentIndices.size());
    for (size_t i = 0; i < parentIndices.size(); i++) {
        result.push_back(exportOrder[parentIndices[i]].channel);
    }
    return result;
}

void ConfigurationFile::OptimizeChannelUse(vector<ExportOrderEntry>& mapping) {
    for (size_t i = 0; i < mapping.size(); i++) {
        const vector<FilterGraphNode*>& children = mapping[i].node->GetChildren();
        if (children.size() == 1) {
            FilterGraphNode* child = children[0];
            OutputChannel* output = dynamic_cast<OutputChannel*>(child->pFilter);
            if (child->GetParents().size() == 1 && // A straight line leads to this child and
                !(output != nullptr && child->GetChildren().size() == 0)) { // it's not a final output
                for (size_t j = i + 1; j < mapping.size(); j++) {
                    if (mapping[j].node == child) {
                        mapping[j].channel = mapping[i].channel;
                        break;
                    }
                }
            }
        }
    }
}

void ConfigurationFile::CreateNewSplitPoint(const string& name) {
    unordered_set<FilterGraphNode*> allNodes = FilterGraphNodeUtils::MapGraph(splitPoints[0].Roots);

    vector<FilterGraphNode*> nodes;
    for (FilterGraphNode* node : allNodes) {
        OutputChannel* output = dynamic_cast<OutputChannel*>(node->pFilter);
        if (output != nullptr && node->GetChildren().size() == 0) {
            nodes.push_back(node);
        }
    }

    for (size_t i = 0; i < nodes.size(); i++) {
        OutputChannel* output = dynamic_cast<OutputChannel*>(nodes[i]->pFilter);
        nodes[i] = nodes[i]->AddChild(new InputChannel(output->Channel));
    }

    // Sort split points to match root channel order
    if (nodes.size() != 0) {
        InputChannel* firstInput = dynamic_cast<InputChannel*>(nodes[0]->pFilter);
        if (firstInput->Channel != ReferenceChannel::Unknown) {
            vector<ReferenceChannel> rootChannels;
            rootChannels.reserve(InputChannels.size());
            for (size_t i = 0; i < InputChannels.size(); i++) {
                rootChannels.push_back(dynamic_cast<InputChannel*>(InputChannels[i].root->pFilter)->Channel);
            }
            for (size_t i = 0; i + 1 < nodes.size(); i++) {
                InputChannel* nodeInput = dynamic_cast<InputChannel*>(nodes[i]->pFilter);
                if (rootChannels[i] != nodeInput->Channel) {
                    for (size_t j = i + 1; j < nodes.size(); j++) {
                        InputChannel* otherInput = dynamic_cast<InputChannel*>(nodes[j]->pFilter);
                        if (rootChannels[i] == otherInput->Channel) {
                            swap(nodes[i], nodes[j]);
                            break;
                        }
                    }
                }
            }
        }
    }

    splitPoints.push_back(SplitPoint(name, nodes));
}

void ConfigurationFile::AddSplitPoint(int index, const string& name) {
    if (index != (int)splitPoints.size()) {
        vector<FilterGraphNode*> start;
        start.reserve(splitPoints[index].Roots.size());
        for (size_t i = 0; i < splitPoints[index].Roots.size(); i++) {
            start.push_back(splitPoints[index].Roots[i]);
        }
        for (size_t i = 0; i < start.size(); i++) {
            ReferenceChannel channel = dynamic_cast<InputChannel*>(start[i]->pFilter)->Channel;
            start[i] = start[i]->AddAfterParents(new OutputChannel(channel))->AddAfterParents(new InputChannel(channel));
            if (index == 0) {
                InputChannels[i].root = start[i];
            }
        }
        splitPoints.insert(splitPoints.begin() + index, SplitPoint(name, start));
    } else {
        CreateNewSplitPoint(name);
        const vector<FilterGraphNode*>& end = splitPoints[splitPoints.size() - 1].Roots;
        for (size_t i = 0; i < end.size(); i++) {
            end[i]->AddChild(new OutputChannel(dynamic_cast<InputChannel*>(end[i]->pFilter)));
        }
    }
}

void ConfigurationFile::ClearSplitPoint(int index) {
    if (index == (int)splitPoints.size() - 1) { // Last split can be cleared and replaced with new outputs
        const vector<FilterGraphNode*>& roots = splitPoints[index].Roots;
        for (size_t i = 0; i < roots.size(); i++) {
            roots[i]->DetachChildren();
            roots[i]->AddChild(new OutputChannel(dynamic_cast<InputChannel*>(roots[i]->pFilter)));
        }
    } else { // General case: clear the children and use the next split to fetch the outputs
        const vector<FilterGraphNode*>& roots = splitPoints[index].Roots;
        const vector<FilterGraphNode*>& next = splitPoints[index + 1].Roots;
        for (size_t i = 0; i < roots.size(); i++) {
            ReferenceChannel channel = dynamic_cast<InputChannel*>(roots[i]->pFilter)->Channel;
            FilterGraphNode* equivalent = nullptr;
            for (size_t j = 0; j < next.size(); j++) {
                if (dynamic_cast<InputChannel*>(next[j]->pFilter)->Channel == channel) {
                    equivalent = next[j];
                    break;
                }
            }
            roots[i]->DetachChildren();
            FilterGraphNode* equivalentParent = equivalent->GetParents()[0];
            equivalentParent->DetachParents();
            roots[i]->AddChild(equivalentParent);
        }
    }
}

FilterGraphNode* ConfigurationFile::GetSplitPointRoot(int index, ReferenceChannel channel) {
    const vector<FilterGraphNode*>& roots = splitPoints[index].Roots;
    for (size_t i = 0; i < roots.size(); i++) {
        if (dynamic_cast<InputChannel*>(roots[i]->pFilter)->Channel == channel) {
            return roots[i];
        }
    }
    throw InvalidExportChannelException(false, vector<ReferenceChannel>{ channel });
}

FilterGraphNode* ConfigurationFile::GetSplitPointRoot(int index, int channel) {
    if (channel >= 0 && channel < (int)splitPoints[index].Roots.size()) {
        return splitPoints[index].Roots[channel];
    }
    throw InvalidChannelException(to_string(channel));
}

void ConfigurationFile::MergeSplitPointWithNext(int index) {
    const vector<FilterGraphNode*>& roots = splitPoints[index + 1].Roots;
    for (size_t j = 0; j < roots.size(); j++) {
        roots[j]->GetParents()[0]->DetachFromGraph(); // Output of the split at the index
        roots[j]->DetachFromGraph(); // Input of the split at index + 1
    }
    splitPoints.erase(splitPoints.begin() + index + 1);
}

void ConfigurationFile::MergeSplitPoints() {
    int c = (int)splitPoints.size();
    if (c <= 1) {
        return;
    }

    for (int i = 1; i < c; i++) {
        const vector<FilterGraphNode*>& roots = splitPoints[i].Roots;
        for (size_t j = 0; j < roots.size(); j++) {
            roots[j]->GetParents()[0]->DetachFromGraph(); // Output of the previous split
            roots[j]->DetachFromGraph(); // Input of the current split
        }
    }
    splitPoints.erase(splitPoints.begin() + 1, splitPoints.end());
}

void ConfigurationFile::RemoveSplitPoint(int index) {
    if (splitPoints.size() == 1) {
        throw LastSplitPointException();
    }

    if (index == (int)splitPoints.size() - 1) { // Last split can be just removed
        const vector<FilterGraphNode*>& roots = splitPoints[index].Roots;
        for (size_t i = 0; i < roots.size(); i++) {
            roots[i]->DetachFromGraph(false);
        }
    } else { // General case: transfer children from the next set of roots, then swap roots
        const vector<FilterGraphNode*>& roots = splitPoints[index].Roots;
        const vector<FilterGraphNode*>& next = splitPoints[index + 1].Roots;
        for (size_t i = 0; i < roots.size(); i++) {
            ReferenceChannel channel = dynamic_cast<InputChannel*>(roots[i]->pFilter)->Channel;
            FilterGraphNode* equivalent = nullptr;
            for (size_t j = 0; j < next.size(); j++) {
                if (dynamic_cast<InputChannel*>(next[j]->pFilter)->Channel == channel) {
                    equivalent = next[j];
                    break;
                }
            }
            roots[i]->DetachChildren();
            vector<FilterGraphNode*> oldChildren = equivalent->GetChildren();
            equivalent->DetachChildren();
            roots[i]->AddChildren(oldChildren);
        }
        splitPoints[index + 1] = SplitPoint(splitPoints[index + 1].Name, roots);
    }
    splitPoints.erase(splitPoints.begin() + index);
}

void ConfigurationFile::RenameSplitPoint(int index, const string& name) {
    splitPoints[index] = SplitPoint(name, splitPoints[index].Roots);
}
