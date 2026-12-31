using System;
using System.IO;

namespace HyperText.Dom;

/// <summary>A file that the user chose, dropped or pasted. The host provides the content.</summary>
public sealed class HostFile
{
    private const char FirstPrintableCharacter = ' ';
    private const char LastPrintableCharacter = '~';

    private readonly Func<Stream> _open;

    /// <summary>The name, which does not include the directory.</summary>
    public string Name { get; }

    /// <summary>
    /// The media type in lowercase letters, such as <c>image/png</c>, or an empty string if it is
    /// unknown.
    /// </summary>
    public string MediaType { get; }

    /// <summary>The number of bytes.</summary>
    public long Size { get; }

    /// <summary>When the file was changed last.</summary>
    public DateTimeOffset LastModified { get; }

    /// <summary>
    /// The path below the directory that the user chose, or an empty string if the user chose the
    /// file itself.
    /// </summary>
    public string RelativePath { get; }

    /// <summary>Creates a file whose content is in memory.</summary>
    /// <param name="name">The name, which does not include the directory.</param>
    /// <param name="mediaType">The media type, or an empty string.</param>
    /// <param name="content">The content, which must not change.</param>
    /// <param name="lastModified">When the file was changed last, or null for now.</param>
    public HostFile(string name, string mediaType, ReadOnlyMemory<byte> content, DateTimeOffset? lastModified = null)
        : this(name, mediaType, content.Length, () => OpenMemory(content), lastModified)
    {
    }

    /// <summary>Creates a file whose content is somewhere else.</summary>
    /// <param name="name">The name, which does not include the directory.</param>
    /// <param name="mediaType">The media type, or an empty string.</param>
    /// <param name="size">The number of bytes.</param>
    /// <param name="open">
    /// Opens the content. Each call returns a new stream that starts at the beginning.
    /// </param>
    /// <param name="lastModified">When the file was changed last, or null for now.</param>
    /// <param name="relativePath">
    /// The path below the directory that the user chose, or an empty string.
    /// </param>
    public HostFile(string name, string mediaType, long size, Func<Stream> open, DateTimeOffset? lastModified = null, string relativePath = "")
    {
        Name = name;
        MediaType = mediaType.AsSpan().ContainsAnyExceptInRange(FirstPrintableCharacter, LastPrintableCharacter)
            ? ""
            : AsciiLetters.ToLower(mediaType);
        Size = size;
        _open = open;
        LastModified = lastModified ?? DateTimeOffset.UtcNow;
        RelativePath = relativePath;
    }

    /// <summary>Opens the content.</summary>
    /// <returns>A new stream, which the caller has to dispose.</returns>
    public Stream OpenRead()
    {
        return _open();
    }

    private static MemoryStream OpenMemory(ReadOnlyMemory<byte> content)
    {
        return new MemoryStream(content.ToArray(), false);
    }
}
