#ifndef CONVOLUTIONBOXFORMATCONFIGURATIONFILE_H
#define CONVOLUTIONBOXFORMATCONFIGURATIONFILE_H

#include <string>
#include <vector>

#include "../../export.h"
#include "../../Cavern/Channels/referenceChannel.h"
#include "configurationFile.h"

/// \brief A file format only supporting matrix mixing and convolution filters.
class DLL_EXPORT ConvolutionBoxFormatConfigurationFile : public ConfigurationFile {
public:
    /// CBFM marker.
    static const int syncWord;

    /// File extension of Convolution Box Format configuration files. No dot before the extension.
    static std::string Extension();

    /// Sample rate of the convolution filters used.
    int GetSampleRate() const { return sampleRate; }

    std::string GetFileExtension() const override { return Extension(); }

    /// Convert another configuration file to Convolution Box Format with the default convolution length of 65536 samples.
    ConvolutionBoxFormatConfigurationFile(ConfigurationFile* other, int sampleRate);

    /// Convert another configuration file to Convolution Box Format with a custom convolution length.
    ConvolutionBoxFormatConfigurationFile(ConfigurationFile* other, int sampleRate, int convolutionLength);

    /// Create an empty file for a custom channel count.
    ConvolutionBoxFormatConfigurationFile(const std::string& name, int sampleRate, int channelCount);

    /// Create an empty file for a custom layout.
    ConvolutionBoxFormatConfigurationFile(const std::string& name, int sampleRate, const std::vector<ReferenceChannel>& inputs);

    /// Read a Convolution Box Format from a file.
    explicit ConvolutionBoxFormatConfigurationFile(const std::string& path);

    // Keep the base class's Export(std::ostream&) overload visible alongside the path overload.
    using ConfigurationFile::Export;

    void Export(const std::string& path) override;

private:
    /// Sample rate of the convolution filters used.
    int sampleRate;

    /// Parses a Convolution Box Format file to a filter graph, returns its root nodes.
    /// \remarks Merge nodes can be created, calling Optimize() is recommended.
    static std::vector<InputChannelEntry> Parse(const std::string& path);

    /// Throw an UnsupportedFilterException if it's not a convolution or a merge point.
    void ValidateForExport();
};

#endif // CONVOLUTIONBOXFORMATCONFIGURATIONFILE_H
