using System;
using System.Collections.Immutable;
using System.Threading.Tasks;
using Avalonia.Input;
using Avalonia.Input.Platform;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Avalonia.Transfer;

// The content of the clipboard. Another program can change it at any time.
internal sealed class ClipboardContent : TransferSource
{
    private readonly IClipboard _clipboard;
    private readonly ImmutableArray<DataFormat> _formats;

    public override ImmutableArray<TransferFile> Files { get; }

    private ClipboardContent(IClipboard clipboard, ImmutableArray<DataFormat> formats, ImmutableArray<TransferFile> files)
    {
        _clipboard = clipboard;
        _formats = formats;
        Files = files;
    }

    public static async Task<ClipboardContent> Read(IClipboard clipboard)
    {
        ImmutableArray<DataFormat> formats = [.. await clipboard.GetDataFormatsAsync()];
        var items = await clipboard.TryGetFilesAsync();
        return new ClipboardContent(clipboard, formats, StorageFile.CreateAll(items));
    }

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

    public override async Task<string?> ReadMarkup(int maximumSize)
    {
        var content = await _clipboard.TryGetValueAsync(ClipboardMarkup.Format);
        return content is { Length: > 0 } && content.Length <= maximumSize
            ? ClipboardMarkup.Decode(content)
            : null;
    }

    public override async Task<byte[]?> ReadPicture()
    {
        return await _clipboard.TryGetBitmapAsync() is { } bitmap
            ? await PictureEncoder.Encode(bitmap)
            : null;
    }

    public override Task<string?> ReadText()
    {
        return _clipboard.TryGetTextAsync();
    }
}
