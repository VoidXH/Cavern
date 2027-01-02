#ifndef BYPASSFILTER_H
#define BYPASSFILTER_H

#include <string>

#include "../../export.h"
#include "BaseClasses/filter.h"

/// A filter that doesn't modify its input.
class DLL_EXPORT BypassFilter : public Filter {
public:
    /// Display name of this filter.
    std::string Name;

    /// Constructs a bypass filter with a display name.
    BypassFilter(const std::string& name) : Name(name) { }

    /// Leaves the input samples unchanged.
    void Process(float* samples, int len) override;
    /// Leaves the selected interleaved channel unchanged.
    void Process(float* samples, int len, int channel, int channels) override;
    /// Creates a copy of this filter.
    Filter* Clone() const override;
    /// Gets the display name of this filter.
    std::string ToString() const override;
};

#endif // BYPASSFILTER_H
