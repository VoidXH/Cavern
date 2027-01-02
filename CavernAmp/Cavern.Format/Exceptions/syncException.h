#ifndef SYNCEXCEPTION_H
#define SYNCEXCEPTION_H

#include <stdexcept>

/// \brief Tells if a sync word check has failed.
class SyncException : public std::runtime_error {
public:
    /// Tells if a sync word check has failed.
    SyncException() : std::runtime_error("Sync word check has failed. The bitstream is damaged, invalid, or detected as a wrong codec.") { }
};

#endif // SYNCEXCEPTION_H
