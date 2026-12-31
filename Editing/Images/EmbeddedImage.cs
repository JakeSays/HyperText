using System;
using System.Globalization;

namespace HyperText.Editing.Images;

/// <summary>
/// A picture that is a part of a message. The HTML refers to it with the URI <c>cid:</c> and the
/// content ID, so the host has to send the file along with the HTML.
/// </summary>
public sealed class EmbeddedImage
{
    internal const string Scheme = "cid:";

    /// <summary>
    /// The name for the header <c>Content-ID</c>. It is unique, and does not contain the brackets
    /// around it.
    /// </summary>
    public string ContentId { get; }

    /// <summary>The kind of the file, for example <c>image/png</c>.</summary>
    public string MediaType { get; }

    /// <summary>The name that a mail program displays for the file.</summary>
    public string FileName { get; }

    /// <summary>The bytes of the file.</summary>
    public ReadOnlyMemory<byte> Data { get; }

    // The URI in the HTML. The content ID only consists of characters that are allowed there.
    internal string Uri => Scheme + ContentId;

    private EmbeddedImage(string contentId, string mediaType, string fileName, ReadOnlyMemory<byte> data)
    {
        ContentId = contentId;
        MediaType = mediaType;
        FileName = fileName;
        Data = data;
    }

    // A URI that contains the whole file
    internal string CreateDataUri()
    {
        return $"data:{MediaType};base64,{Convert.ToBase64String(Data.Span)}";
    }

    // The number is for the name of a picture that lacks one.
    internal static EmbeddedImage Create(ReadOnlyMemory<byte> file, ImageFileType type, int number, string? fileName = null)
    {
        var id = string.Create(CultureInfo.InvariantCulture, $"{Guid.NewGuid():N}@htmlcontrol");
        var name = string.IsNullOrWhiteSpace(fileName)
            ? string.Create(CultureInfo.InvariantCulture, $"image{number}.{type.Extension}")
            : fileName;
        return new EmbeddedImage(id, type.MediaType, name, file);
    }
}
