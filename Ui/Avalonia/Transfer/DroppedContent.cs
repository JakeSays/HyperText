using System;
using System.Collections.Immutable;
using System.Threading.Tasks;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Avalonia.Transfer;

// What the user drags over the control or drops there. The platform only offers the content during
// the event, so the first access reads everything at once.
internal sealed class DroppedContent : TransferSource
{
    private readonly IDataTransfer _data;
    private bool _isRead;

    // In the form of the platform, or null
    private byte[]? _markup;

    private Bitmap? _picture;
    private string? _text;

    public override ImmutableArray<TransferFile> Files { get; }

    public DroppedContent(IDataTransfer data)
    {
        _data = data;
        Files = StorageFile.CreateAll(data.TryGetFiles());
    }

    public override bool Contains(TransferFormat format)
    {
        return format switch
        {
            TransferFormat.Files => _data.Contains(DataFormat.File),
            TransferFormat.Markup => _data.Contains(ClipboardMarkup.Format),
            TransferFormat.Picture => _data.Contains(DataFormat.Bitmap),
            TransferFormat.Text => _data.Contains(DataFormat.Text),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "The format is not defined."),
        };
    }

    public override Task<string?> ReadMarkup(int maximumSize)
    {
        ReadContent();
        var markup = _markup is { Length: > 0 } && _markup.Length <= maximumSize
            ? ClipboardMarkup.Decode(_markup)
            : null;
        return Task.FromResult(markup);
    }

    public override async Task<byte[]?> ReadPicture()
    {
        ReadContent();
        if (_picture is not { } picture)
        {
            return null;
        }

        _picture = null;
        return await PictureEncoder.Encode(picture);
    }

    public override Task<string?> ReadText()
    {
        ReadContent();
        return Task.FromResult(_text);
    }

    private void ReadContent()
    {
        if (!_isRead)
        {
            _isRead = true;
            _markup = _data.TryGetValue(ClipboardMarkup.Format);
            _picture = _data.TryGetBitmap();
            _text = _data.TryGetText();
        }
    }
}
