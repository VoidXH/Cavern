#ifndef IEXPORTABLE_H
#define IEXPORTABLE_H

#include <ostream>
#include <string>

/// \brief Interface for a format that can be exported to a file.
class IExportable {
public:
    /// Extension of the main file created with Export(path). If multiple files are created, this is the extension of the root file.
    /// This should be displayed on export dialogs. This value shall not include the dot before the extension.
    virtual std::string GetFileExtension() const = 0;

    /// Export this object to a target stream.
    /// \param stream Target stream to write to
    virtual void Export(std::ostream& stream) = 0;

    /// Export this object to a target file.
    /// \param path Location of the target file
    virtual void Export(const std::string& path) = 0;

    virtual ~IExportable() { }
};

#endif // IEXPORTABLE_H
