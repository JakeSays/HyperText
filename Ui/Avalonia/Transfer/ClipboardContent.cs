using System;
using System.Collections.Immutable;
using System.Threading.Tasks;
using Avalonia.Input;
using Avalonia.Input.Platform;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Avalonia.Transfer;

/// <summary>
/// The content of the clipboard, including HTML, which Avalonia itself does not support. Another
/// program can change the clipboard at any time, so use an object only once.
/// </summary>
public sealed class ClipboardContent : TransferSource
{
    private readonly IClipboard _clipboard;
    private readonly ImmutableArray<DataFormat> _formats;

    /// <summary>
    /// The files and folders, or an empty list. All of them are <see cref="StorageFile" /> objects.
    /// </summary>
    public override ImmutableArray<TransferFile> Files { get; }

    private ClipboardContent(IClipboard clipboard, ImmutableArray<DataFormat> formats, ImmutableArray<TransferFile> files)
    {
        _clipboard = clipboard;
        _formats = formats;
        Files = files;
    }

    /// <summary>
    /// Reads the list of the available forms and the files. All other forms follow with the
    /// methods of the result.
    /// </summary>
    /// <param name="clipboard">The clipboard of the window.</param>
    /// <returns>The content.</returns>
    public static async Task<ClipboardContent> Read(IClipboard clipboard)
    {
        ImmutableArray<DataFormat> formats = [.. await clipboard.GetDataFormatsAsync()];
        var items = await clipboard.TryGetFilesAsync();
        return new ClipboardContent(clipboard, formats, StorageFile.CreateAll(items));
    }

    /// <summary>Checks whether the content exists in a form. This does not read it.</summary>
    /// <param name="format">The form.</param>
    /// <returns>True if the other program offers this form.</returns>
    public override bool Contains(TransferFormat format)
    {
        return format switch
        {
            TransferFormat.Files => _formats.Contains(DataFormat.File),
            TransferFormat.Markup => _formats.Contains(ClipboardMarkup.Format),
            TransferFormat.Picture => _formats.Contains(DataFormat.Bitmap),
            TransferFormat.Text => _formats.Contains(DataFormat.Text),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "The format is not defined."),
        };
    }

    /// <summary>Reads the HTML.</summary>
    /// <param name="maximumSize">The limit in bytes.</param>
    /// <returns>
    /// The markup, which can be a whole document or only a part of one, or null if it is missing or
    /// larger than the limit.
    /// </returns>
    public override async Task<string?> ReadMarkup(int maximumSize)
    {
        var content = await _clipboard.TryGetValueAsync(ClipboardMarkup.Format);
        return content is { Length: > 0 } && content.Length <= maximumSize
            ? ClipboardMarkup.Decode(content)
            : null;
    }

    /// <summary>Reads a picture that consists of pixels.</summary>
    /// <returns>The content of a PNG file, or null if the picture is missing.</returns>
    public override async Task<byte[]?> ReadPicture()
    {
        return await _clipboard.TryGetBitmapAsync() is { } bitmap
            ? await PictureEncoder.Encode(bitmap)
            : null;
    }

    /// <summary>Reads the plain text.</summary>
    /// <returns>The text, or null if it is missing.</returns>
    public override Task<string?> ReadText()
    {
        return _clipboard.TryGetTextAsync();
    }
}
