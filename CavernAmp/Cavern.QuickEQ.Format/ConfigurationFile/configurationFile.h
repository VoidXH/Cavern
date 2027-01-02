#ifndef CONFIGURATIONFILE_H
#define CONFIGURATIONFILE_H

#include <ostream>
#include <string>
#include <vector>

#include "../../export.h"
#include "../../Cavern/Channels/referenceChannel.h"
#include "../../Cavern/Filters/Utilities/filterGraphNode.h"
#include "../Filters/endpointFilter.h"
#include "../../Cavern.Format/Common/iExportable.h"
#include "splitPoint.h"

/// \brief An input channel's display name and its root graph node.
struct InputChannelEntry {
    /// Display name of the channel.
    std::string name;
    /// Root node of the channel's filter graph.
    FilterGraphNode* root;
};

/// \brief A node and its assigned channel index in an export order.
struct ExportOrderEntry {
    /// The graph node.
    FilterGraphNode* node;
    /// The channel index, negative for virtual channels.
    int channel;
};

/// \brief Full parsed setup of a freely configurable system-wide equalizer or audio processor software.
class DLL_EXPORT ConfigurationFile : public IExportable {
public:
    /// Root nodes of each channel, start attaching their filters as a children chain. These nodes must contain InputChannel filters.
    std::vector<InputChannelEntry> InputChannels;

    /// Named points where the configuration file can be separated to new sections. Split points only consist of input nodes after the
    /// previous split point's output nodes.
    const std::vector<SplitPoint>& GetSplitPoints() const { return splitPoints; }

    /// Export this configuration to a target stream. Not implemented by the base class.
    void Export(std::ostream& stream) override;

    int GetChannelIndex(EndpointFilter* channel);

    /// Remove as many merge nodes (null filters) as possible.
    void Optimize();

    /// Add a new split with a custom name at a specific index of the split points.
    void AddSplitPoint(int index, const std::string& name);

    /// Clears all filters in one of the split points by index.
    void ClearSplitPoint(int index);

    /// Get the node for a split point's (referenced with an index) given channel.
    FilterGraphNode* GetSplitPointRoot(int index, ReferenceChannel channel);

    /// Get the node for a split point's (referenced with an index) given channel.
    FilterGraphNode* GetSplitPointRoot(int index, int channel);

    /// Merge the filters of the split point at the given index and the next one.
    void MergeSplitPointWithNext(int index);

    /// Remove any splits, leave only one continuous graph of filters.
    void MergeSplitPoints();

    /// Removes one of the split points by index and clears all the filters it contains.
    void RemoveSplitPoint(int index);

    /// Change the name of an existing split point at a given index.
    void RenameSplitPoint(int index, const std::string& name);

    virtual ~ConfigurationFile();

protected:
    /// Named points where the configuration file can be separated to new sections.
    std::vector<SplitPoint> splitPoints;

    /// Copy constructor from any other configuration file.
    ConfigurationFile(const ConfigurationFile& other);

    /// Construct a configuration file from a partial filter graph, a single split point.
    explicit ConfigurationFile(SplitPoint splitPoint);

    /// Construct a configuration file from a complete filter graph, including splitting to split points.
    /// \remarks It's mandatory to have the corresponding output channels to close the split point.
    explicit ConfigurationFile(const std::vector<SplitPoint>& splitPoints);

    /// Construct a configuration file from a complete filter graph, with references to its input channels.
    /// \remarks It's mandatory to have the corresponding output channels to close the split point.
    ConfigurationFile(const std::string& name, const std::vector<InputChannelEntry>& inputChannels);

    /// Create an empty configuration file for a standard layout of the given channel count.
    /// \remarks It's mandatory to have the corresponding output channels to close the split point. Call FinishEmpty() at the end of
    /// your constructor to add closing OutputChannels.
    ConfigurationFile(const std::string& name, int channelCount);

    /// Create an empty configuration file with the passed input channels.
    /// \remarks It's mandatory to have the corresponding output channels to close the split point. Call FinishEmpty(channels) at the
    /// end of your constructor to add closing OutputChannels.
    ConfigurationFile(const std::string& name, const std::vector<ReferenceChannel>& inputs);

    /// Create an empty configuration file with the passed input channel names/labels.
    /// \remarks It's mandatory to have the corresponding output channels to close the split point. Call FinishEmpty() at the end of
    /// your constructor to add closing OutputChannels.
    ConfigurationFile(const std::string& name, const std::vector<std::string>& inputs);

    /// Add the necessary OutputChannel entries for an empty configuration file.
    void FinishEmpty();

    /// Add the necessary OutputChannel entries for an empty configuration file faster when the exact channels are known.
    void FinishEmpty(const std::vector<ReferenceChannel>& channels);

    /// Get the nodes in topological order in which they can be exported to a linear description of the graph.
    std::vector<ExportOrderEntry> GetExportOrder();

    /// Get the node indices in the export order of the parents of the node at the given index.
    std::vector<int> GetExportedParentIndices(const std::vector<ExportOrderEntry>& exportOrder, int index);

    /// Get the channels of the node at a given index in an export order created with GetExportOrder.
    std::vector<int> GetExportedParents(const std::vector<ExportOrderEntry>& exportOrder, int index);

    /// Adds an entry to the split points with the current state of the configuration (to the end), creating new InputChannels after
    /// each existing OutputChannel.
    void CreateNewSplitPoint(const std::string& name);

    /// When generating a mapping, where each node has their own virtual channel, merge them to a single virtual channel if they form
    /// a single line in the graph.
    /// \param mapping Node - channel mapping to optimize, virtual channels take negative indices
    static void OptimizeChannelUse(std::vector<ExportOrderEntry>& mapping);

    /// Recursive part of the Optimize() function.
    /// \returns Optimization was done and the children of the passed node was modified.
    static bool Optimize(FilterGraphNode* node);
};

#endif // CONFIGURATIONFILE_H
