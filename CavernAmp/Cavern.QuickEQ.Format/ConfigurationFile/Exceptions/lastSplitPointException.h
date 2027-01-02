#ifndef LASTSPLITPOINTEXCEPTION_H
#define LASTSPLITPOINTEXCEPTION_H

#include <stdexcept>

/// \brief Thrown when a channel was used before it was created.
class LastSplitPointException : public std::runtime_error {
public:
    /// Thrown when a channel was used before it was created.
    LastSplitPointException() : std::runtime_error("The last split point can't be removed, configuration files are made of at least one working unit (split point).") { }
};

#endif // LASTSPLITPOINTEXCEPTION_H
