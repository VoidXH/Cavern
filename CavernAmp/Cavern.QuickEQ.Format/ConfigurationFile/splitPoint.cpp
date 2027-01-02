#include <stdexcept>

#include "../Filters/outputChannel.h"
#include "splitPoint.h"

SplitPoint::SplitPoint(const std::string& name, const std::vector<FilterGraphNode*>& roots) {
    Name = name;
    Roots = roots;
}

int SplitPoint::GetNodeCount() {
    std::unordered_set<FilterGraphNode*> visited;
    int result = 0;
    for (size_t i = 0; i < Roots.size(); i++) {
        result += 1 + CountChildren(Roots[i], visited);
    }
    return result;
}

int SplitPoint::CountChildren(FilterGraphNode* node, std::unordered_set<FilterGraphNode*>& visited) {
    int result = 0;
    const std::vector<FilterGraphNode*>& children = node->GetChildren();
    for (size_t i = 0; i < children.size(); i++) {
        FilterGraphNode* child = children[i];
        if (visited.find(child) != visited.end()) {
            continue;
        }
        visited.insert(child);
        if (dynamic_cast<OutputChannel*>(child->pFilter) != nullptr) {
            result++;
        } else {
            result += 1 + CountChildren(child, visited);
        }
    }
    return result;
}

SplitPoint SplitPoint::Clone() {
    std::vector<FilterGraphNode*> roots(Roots.size());
    std::unordered_map<FilterGraphNode*, FilterGraphNode*> cloned;
    int clonedNodes = 0;
    for (size_t ch = 0; ch < Roots.size(); ch++) {
        roots[ch] = new FilterGraphNode(*Roots[ch]);
        cloned[Roots[ch]] = roots[ch];
        clonedNodes++;
        const std::vector<FilterGraphNode*>& children = Roots[ch]->GetChildren();
        for (size_t child = 0; child < children.size(); child++) {
            clonedNodes += CloneNode(Roots[ch], children[child], cloned);
        }
    }

    if (clonedNodes == GetNodeCount()) {
        return SplitPoint(Name, roots);
    } else {
        throw std::logic_error("The wrong number of nodes was cloned.");
    }
}

int SplitPoint::CloneNode(FilterGraphNode* parent, FilterGraphNode* current,
                          std::unordered_map<FilterGraphNode*, FilterGraphNode*>& cloned) {
    auto it = cloned.find(current);
    if (it != cloned.end()) {
        cloned[parent]->AddChild(it->second);
        return 0;
    }

    FilterGraphNode* clonedParent = cloned[parent];
    FilterGraphNode* clone = new FilterGraphNode(*current);
    clonedParent->AddChild(clone);
    cloned[current] = clone;

    int newNodes = 1;
    if (dynamic_cast<OutputChannel*>(current->pFilter) != nullptr) {
        return newNodes;
    }

    const std::vector<FilterGraphNode*>& children = current->GetChildren();
    for (size_t i = 0; i < children.size(); i++) {
        newNodes += CloneNode(current, children[i], cloned);
    }
    return newNodes;
}
