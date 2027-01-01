using System;
using System.IO;
using HyperText.Dom;
using HyperText.Dom.Uris;

namespace HyperText.Ui.Common.Fields;

// Creates the files for a form.
internal static class HostFiles
{
    // As in browsers, the media type depends on the name and not on the content. The path starts
    // with the directory that the user has chosen, or is empty for a single file.
    public static HostFile Create(string name, ulong? size, Func<Stream> open, DateTimeOffset? lastModified, string relativePath)
    {
        return new HostFile(name, FileTypes.FindMediaType(name), (long)(size ?? 0), open, lastModified, relativePath);
    }
}
