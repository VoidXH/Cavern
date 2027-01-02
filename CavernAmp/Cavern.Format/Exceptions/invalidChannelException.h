#ifndef INVALIDCHANNELEXCEPTION_H
#define INVALIDCHANNELEXCEPTION_H

#include <stdexcept>
#include <string>

/// \brief Tells if some channels are not supported by the operation.
class InvalidChannelException : public std::runtime_error {
public:
    /// Tells if a channel is not supported by the operation.
    explicit InvalidChannelException(const std::string& name) : std::runtime_error("A channel (" + name + ") is not supported by the operation.") { }
};

#endif // INVALIDCHANNELEXCEPTION_H
