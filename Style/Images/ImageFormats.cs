using System;

namespace HyperText.Style.Images;

// The formats that the painter can display. Authors list several files with their formats, and the
// first suitable one counts.
internal class ImageFormats
{
    private const string AvifType = "image/avif";

    // The decoder for this format is a separate library, and only some messages need it. So the
    // search for it starts with the first question.
    private readonly Func<bool> _supportsAvif;

    public ImageFormats(Func<bool> supportsAvif)
    {
        _supportsAvif = supportsAvif;
    }

    // If the type is missing, the image could have any format, so a browser tries to display it.
    public virtual bool Supports(string? mediaType)
    {
        if (mediaType is null)
        {
            return true;
        }

        var separator = mediaType.IndexOf(';');
        var name = separator < 0
            ? mediaType
            : mediaType[..separator];
        return name.Trim().ToLowerInvariant() switch
        {
            "" or
            "image/jpeg" or
            "image/pjpeg" or
            "image/jpg" or
            "image/png" or
            "image/x-png" or
            "image/apng" or
            "image/gif" or
            "image/webp" or
            "image/bmp" or
            "image/x-icon" or
            "image/vnd.microsoft.icon" or
            "image/svg+xml" => true,
            AvifType => _supportsAvif(),
            _ => false,
        };
    }
}
