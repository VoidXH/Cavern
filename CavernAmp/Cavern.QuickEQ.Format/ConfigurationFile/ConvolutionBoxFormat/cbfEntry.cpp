#include <cstring>
#include <sstream>
#include <stdexcept>
#include <streambuf>
#include <string>

#include "../../../Cavern.Format/Utilities/streamExtensions.h"
#include "cbfEntry.h"
#include "convolutionEntry.h"
#include "matrixEntry.h"

namespace {
    /// \brief A read-only stream buffer wrapping a fixed memory buffer without copying it.
    class BufferInputStreamBuf : public std::streambuf {
    public:
        /// \param data The buffer to read from.
        /// \param length The number of bytes in \p data.
        /// \param position The starting byte offset.
        BufferInputStreamBuf(const unsigned char* data, int length, int position) {
            base = reinterpret_cast<char*>(const_cast<unsigned char*>(data));
            end = base + length;
            setg(base + position, base + position, end);
        }

        /// Supports tellg() by reporting the current get position relative to the buffer start.
        virtual std::streampos seekoff(std::streamoff offset, std::ios_base::seekdir direction, std::ios_base::openmode which) {
            if ((which & std::ios_base::in) == 0) {
                return std::streampos(-1);
            }
            char* target;
            if (direction == std::ios_base::beg) {
                target = base + offset;
            } else if (direction == std::ios_base::cur) {
                target = gptr() + offset;
            } else {
                target = end + offset;
            }
            if (target < base || target > end) {
                return std::streampos(-1);
            }
            setg(target, target, end);
            return std::streampos(target - base);
        }

    private:
        /// The start of the wrapped buffer.
        char* base;
        /// One past the end of the wrapped buffer.
        char* end;
    };
}

CBFEntry* CBFEntry::Read(std::istream& stream) {
    int type = StreamExtensions::ReadByte(stream);
    switch (type) {
        case 0:
            return new MatrixEntry(stream);
        case 1:
            return new ConvolutionEntry(stream);
        default:
            throw std::logic_error("NotImplementedException");
    }
}

CBFEntry* DLL_EXPORT CBFEntry_Read(const unsigned char* data, int length, int* position) {
    if (data == nullptr || position == nullptr || *position < 0 || *position >= length) {
        return nullptr;
    }
    BufferInputStreamBuf buffer(data, length, *position);
    std::istream stream(&buffer);
    try {
        CBFEntry* entry = CBFEntry::Read(stream);
        *position = (int)stream.tellg();
        return entry;
    } catch (...) {
        return nullptr;
    }
}

int DLL_EXPORT CBFEntry_GetType(CBFEntry* entry) {
    if (dynamic_cast<MatrixEntry*>(entry) != nullptr) {
        return 0;
    }
    return 1;
}

int DLL_EXPORT CBFEntry_Write(CBFEntry* entry, unsigned char* buffer, int bufferLength) {
    if (entry == nullptr || buffer == nullptr || bufferLength < 0) {
        return -1;
    }
    std::ostringstream stream(std::ios::binary | std::ios::out);
    entry->Write(stream);
    std::string result = stream.str();
    if ((int)result.size() > bufferLength) {
        return -1;
    }
    memcpy(buffer, result.data(), result.size());
    return (int)result.size();
}

void DLL_EXPORT CBFEntry_Dispose(CBFEntry* entry) {
    delete entry;
}
