using System;
using System.Collections.Immutable;

namespace HyperText.Dom.Events;

/// <summary>The content of the clipboard or of a drag, in one or more formats.</summary>
public sealed class DataTransfer
{
    private const string PlainText = "text/plain";
    private const string UriList = "text/uri-list";
    private const string FilesType = "Files";
    private const char UriCommentMark = '#';

    /// <summary>The effect of dropping the content at the current place.</summary>
    public DropEffect DropEffect { get; set; }

    /// <summary>
    /// What the source allows. After the start of the drag, setting the value does nothing.
    /// </summary>
    public AllowedDropEffects AllowedEffects
    {
        get;
        set
        {
            if (IsChangeable)
            {
                field = value;
            }
        }
    }

    /// <summary>All texts and files.</summary>
    public DataTransferItemList Items { get; }

    /// <summary>The formats of all texts, and the word <c>Files</c> if there are files.</summary>
    public ImmutableArray<string> Types
    {
        get
        {
            var types = ImmutableArray.CreateBuilder<string>();
            var hasFiles = false;
            foreach (var item in Items)
            {
                if (item.Kind is DataTransferItemKind.Text)
                {
                    types.Add(item.MediaType);
                }
                else
                {
                    hasFiles = true;
                }
            }

            if (hasFiles)
            {
                types.Add(FilesType);
            }

            return types.DrainToImmutable();
        }
    }

    /// <summary>
    /// All files. While the content is still over the document, the list is empty.
    /// </summary>
    public ImmutableArray<HostFile> Files
    {
        get
        {
            var files = ImmutableArray.CreateBuilder<HostFile>();
            foreach (var item in Items)
            {
                if (item.GetFile() is { } file)
                {
                    files.Add(file);
                }
            }

            return files.DrainToImmutable();
        }
    }

    /// <summary>
    /// The element whose picture follows the pointer, or null for the usual picture.
    /// </summary>
    public Element? DragImage { get; private set; }

    /// <summary>The horizontal place of the pointer in the picture.</summary>
    public int DragImageX { get; private set; }

    /// <summary>The vertical place of the pointer in the picture.</summary>
    public int DragImageY { get; private set; }

    internal DataTransferAccess Access { get; set; }

    internal bool IsChangeable => Access is DataTransferAccess.ReadWrite;

    internal bool IsReadable => Access is not DataTransferAccess.Protected;

    /// <summary>Creates empty content.</summary>
    public DataTransfer()
    {
        Items = new DataTransferItemList(this);
    }

    /// <summary>Returns the text in one format.</summary>
    /// <param name="format">
    /// The media type, <c>text</c> for plain text, or <c>url</c> for the first URI of a list of
    /// URIs.
    /// </param>
    /// <returns>
    /// The text, or an empty string if the content lacks this format or is still over the document.
    /// </returns>
    public string GetData(string format)
    {
        var name = AsciiLetters.ToLower(format);
        var text = Items.FindText(GetMediaType(name))?.GetText() ?? "";
        return name is "url"
            ? FindFirstUri(text)
            : text;
    }

    /// <summary>
    /// Sets the text in one format. If the content cannot be changed anymore, nothing happens.
    /// </summary>
    /// <param name="format">
    /// The media type, <c>text</c> for plain text, or <c>url</c> for a URI.
    /// </param>
    /// <param name="data">The text.</param>
    public void SetData(string format, string data)
    {
        if (!IsChangeable)
        {
            return;
        }

        var mediaType = GetMediaType(AsciiLetters.ToLower(format));
        Items.RemoveTexts(mediaType);
        Items.Add(data, mediaType);
    }

    /// <summary>
    /// Removes texts, but not files. If the content cannot be changed anymore, nothing happens.
    /// </summary>
    /// <param name="format">
    /// The format as for <see cref="SetData" />, or null for all formats.
    /// </param>
    public void ClearData(string? format = null)
    {
        if (!IsChangeable)
        {
            return;
        }

        var mediaType = format is null
            ? null
            : GetMediaType(AsciiLetters.ToLower(format));
        Items.RemoveTexts(mediaType);
    }

    /// <summary>
    /// Chooses the picture that follows the pointer. After the start of the drag, nothing happens.
    /// </summary>
    /// <param name="image">The element that is shown.</param>
    /// <param name="x">The horizontal place of the pointer in the picture.</param>
    /// <param name="y">The vertical place of the pointer in the picture.</param>
    public void SetDragImage(Element image, int x, int y)
    {
        if (IsChangeable)
        {
            DragImage = image;
            DragImageX = x;
            DragImageY = y;
        }
    }

    private static string GetMediaType(string lowercaseFormat)
    {
        return lowercaseFormat switch
        {
            "text" => PlainText,
            "url" => UriList,
            _ => lowercaseFormat,
        };
    }

    private static string FindFirstUri(string list)
    {
        foreach (var line in list.AsSpan().EnumerateLines())
        {
            var uri = line.Trim();
            if (!uri.IsEmpty && uri[0] is not UriCommentMark)
            {
                return uri.ToString();
            }
        }

        return "";
    }
}
