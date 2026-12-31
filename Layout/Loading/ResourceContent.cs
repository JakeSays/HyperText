using System;

namespace HyperText.Layout.Loading;

/// <summary>A file that the application has loaded.</summary>
public sealed class ResourceContent
{
    /// <summary>
    /// Stands for an image that the application has not downloaded, for example because the user
    /// has not allowed it yet. The image gets a placeholder instead of the picture for a broken
    /// one. After a call of <c>ReloadResources</c>, a control requests it again.
    /// </summary>
    public static ResourceContent NotDownloaded { get; } = new(default);

    /// <summary>The bytes of the file.</summary>
    public ReadOnlyMemory<byte> Data { get; }

    /// <summary>
    /// The name of the encoding of a style sheet, for example <c>utf-8</c>. It is part of the
    /// content type in the response of a server or in an email message. If it is null, the
    /// <c>@charset</c> rule of the style sheet applies. If the rule is missing, the encoding is
    /// UTF-8.
    /// </summary>
    public string? Encoding { get; }

    /// <summary>Creates the content.</summary>
    /// <param name="data">The bytes of the file. They must not change after this.</param>
    /// <param name="encoding">The name of the encoding of a style sheet, or null.</param>
    public ResourceContent(ReadOnlyMemory<byte> data, string? encoding = null)
    {
        Data = data;
        Encoding = encoding;
    }
}
