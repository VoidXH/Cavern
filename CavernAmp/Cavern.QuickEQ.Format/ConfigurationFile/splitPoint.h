#ifndef SPLITPOINT_H
#define SPLITPOINT_H

#include <string>
#include <unordered_map>
#include <unordered_set>
#include <vector>

#include "../../export.h"
#include "../../Cavern/Filters/Utilities/filterGraphNode.h"

/// \brief Represents a state in a ConfigurationFile which is a boundary of major steps (like crossover).
class DLL_EXPORT SplitPoint {
public:
    /// User-given title of the split.
    std::string Name;

    /// For each channel, in the order of the ConfigurationFile's channels, the corresponding InputChannel filter.
    std::vector<FilterGraphNode*> Roots;

    /// Represents a state in a ConfigurationFile which is a boundary of major steps (like crossover).
    SplitPoint(const std::string& name, const std::vector<FilterGraphNode*>& roots);

    /// Get how many nodes are in this split.
    int GetNodeCount();

    /// Deep clone all filters from the split point root until the output nodes.
    SplitPoint Clone();

private:
    /// Recursive part of GetNodeCount.
    int CountChildren(FilterGraphNode* node, std::unordered_set<FilterGraphNode*>& visited);

    /// Use DFS to clone nodes and connect them to their cloned parents.
    /// \returns The number of cloned nodes.
    int CloneNode(FilterGraphNode* parent, FilterGraphNode* current,
                  std::unordered_map<FilterGraphNode*, FilterGraphNode*>& cloned);
};

#endif // SPLITPOINT_H
