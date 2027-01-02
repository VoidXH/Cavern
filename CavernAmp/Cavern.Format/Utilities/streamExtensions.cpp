#include <cstring>

#include "streamExtensions.h"

int StreamExtensions::ReadInt32(std::istream& reader) {
    unsigned char bytes[4];
    reader.read(reinterpret_cast<char*>(bytes), 4);
    return (int)((unsigned int)bytes[0] | ((unsigned int)bytes[1] << 8) | ((unsigned int)bytes[2] << 16) | ((unsigned int)bytes[3] << 24));
}

float StreamExtensions::ReadSingle(std::istream& reader) {
    int asInt = ReadInt32(reader);
    float result;
    memcpy(&result, &asInt, sizeof(result));
    return result;
}

int StreamExtensions::ReadByte(std::istream& reader) {
    return reader.get();
}

void StreamExtensions::WriteByte(std::ostream& writer, int value) {
    writer.put((char)value);
}
