#ifndef CBFENTRY_H
#define CBFENTRY_H

#include <istream>
#include <ostream>

#include "../../../export.h"

/// \brief A single filter to be written into a ConvolutionBoxFormatConfigurationFile.
class DLL_EXPORT CBFEntry {
public:
    /// Export this filter.
    virtual void Write(std::ostream& target) = 0;

    /// Get the next entry from a ConvolutionBoxFormatConfigurationFile stream.
    static CBFEntry* Read(std::istream& stream);

    virtual ~CBFEntry() { }
};

#ifdef __cplusplus
extern "C" {
#endif

/// Read the next entry from a Convolution Box Format buffer.
/// \param data The buffer holding the serialized entries.
/// \param length The number of bytes available in \p data.
/// \param position In/out byte offset; advanced past the entry that was read.
/// \returns The entry read, or nullptr on end of buffer or a malformed entry.
CBFEntry* DLL_EXPORT CBFEntry_Read(const unsigned char* data, int length, int* position);
/// Get the type tag of an entry: 0 for a matrix entry, 1 for a convolution entry.
int DLL_EXPORT CBFEntry_GetType(CBFEntry* entry);
/// Write an entry into a buffer.
/// \param entry The entry to serialize.
/// \param buffer The destination buffer.
/// \param bufferLength The capacity of \p buffer in bytes.
/// \returns The number of bytes written, or -1 if the buffer is too small.
int DLL_EXPORT CBFEntry_Write(CBFEntry* entry, unsigned char* buffer, int bufferLength);
/// Dispose an entry created or read through the C API.
void DLL_EXPORT CBFEntry_Dispose(CBFEntry* entry);

#ifdef __cplusplus
}
#endif

#endif // CBFENTRY_H
