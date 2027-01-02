#ifndef UNSUPPORTEDFILTEREXCEPTION_H
#define UNSUPPORTEDFILTEREXCEPTION_H

#include <stdexcept>
#include <string>

#include "../../../Cavern/Filters/BaseClasses/filter.h"

/// \brief The target system does not support the applied filter.
class UnsupportedFilterException : public std::runtime_error {
public:
    /// The target system does not support the applied filter.
    UnsupportedFilterException() : std::runtime_error("The target system does not support the applied filter.") { }

    /// The target system does not support the applied filter.
    explicit UnsupportedFilterException(Filter* filter) :
        std::runtime_error("The target system does not support the applied filter: " + (filter != nullptr ? filter->ToString() : std::string())) { }
};

#endif // UNSUPPORTEDFILTEREXCEPTION_H
