#ifndef STREAMEXTENSIONS_H
#define STREAMEXTENSIONS_H

#include <istream>
#include <ostream>

/// \brief Stream reading/writing functions. Provides functionality similar to BinaryReader with better performance.
class StreamExtensions {
public:
    /// Read a 32-bit signed integer from the stream (little-endian).
    static int ReadInt32(std::istream& reader);

    /// Read a 32-bit floating point number from the stream.
    static float ReadSingle(std::istream& reader);

    /// Read a single byte from the stream, returns -1 on end of file.
    static int ReadByte(std::istream& reader);

    /// Write a single byte to the stream.
    static void WriteByte(std::ostream& writer, int value);

    /// Write any value to the stream as raw bytes.
    template<typename T>
    static void WriteAny(std::ostream& writer, const T& value) {
        writer.write(reinterpret_cast<const char*>(&value), sizeof(T));
    }
};

#endif // STREAMEXTENSIONS_H
