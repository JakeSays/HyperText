namespace HyperText.Dom.Events;

/// <summary>One text or file of a <see cref="DataTransfer" />.</summary>
public sealed class DataTransferItem
{
    private readonly DataTransfer _owner;
    private readonly string? _text;
    private readonly HostFile? _file;

    /// <summary>Whether this is a text or a file.</summary>
    public DataTransferItemKind Kind => _file is null
        ? DataTransferItemKind.Text
        : DataTransferItemKind.File;

    /// <summary>The media type in lowercase letters, such as <c>text/html</c>.</summary>
    public string MediaType { get; }

    internal DataTransferItem(DataTransfer owner, string text, string mediaType)
    {
        _owner = owner;
        _text = text;
        MediaType = mediaType;
    }

    internal DataTransferItem(DataTransfer owner, HostFile file)
    {
        _owner = owner;
        _file = file;
        MediaType = file.MediaType;
    }

    /// <summary>Returns the text.</summary>
    /// <returns>
    /// The text, or null for a file and while the content is still over the document.
    /// </returns>
    public string? GetText()
    {
        return _owner.IsReadable
            ? _text
            : null;
    }

    /// <summary>Returns the file.</summary>
    /// <returns>
    /// The file, or null for a text and while the content is still over the document.
    /// </returns>
    public HostFile? GetFile()
    {
        return _owner.IsReadable
            ? _file
            : null;
    }
}
