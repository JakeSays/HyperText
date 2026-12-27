using System;

namespace Std.Html.Controls.Resources;

/// <summary>A file that the host has loaded.</summary>
public sealed class ResourceContent
{
    /// <summary>The bytes of the file.</summary>
    public ReadOnlyMemory<byte> Data { get; }

    /// <summary>
    /// The encoding of a style sheet, if the server or the message tells it. Otherwise, it comes from the file itself, or is UTF-8.
    /// </summary>
    public string? Charset { get; }

    /// <summary>Creates the content.</summary>
    /// <param name="data">The bytes of the file. They must not change after this.</param>
    /// <param name="charset">The encoding of a style sheet, or null.</param>
    public ResourceContent(ReadOnlyMemory<byte> data, string? charset = null)
    {
        Data = data;
        Charset = charset;
    }
}
