using System;
using System.Collections.Immutable;
using System.Text;
using System.Threading.Tasks;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Common.Tests.Hosting;

// The content of a clipboard, or of something that the user drags
internal sealed class MemorySource : TransferSource
{
    private readonly string? _text;
    private readonly string? _markup;
    private readonly byte[]? _picture;

    public override ImmutableArray<TransferFile> Files { get; }

    public MemorySource(string? text = null, string? markup = null, byte[]? picture = null, ImmutableArray<TransferFile>? files = null)
    {
        _text = text;
        _markup = markup;
        _picture = picture;
        Files = files ?? [];
    }

    public override bool Contains(TransferFormat format)
    {
        return format switch
        {
            TransferFormat.Files => !Files.IsEmpty,
            TransferFormat.Markup => _markup is not null,
            TransferFormat.Picture => _picture is not null,
            TransferFormat.Text => _text is not null,
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "The format is not defined."),
        };
    }

    public override Task<string?> ReadMarkup(int maximumSize)
    {
        var isUsable = _markup is not null && Encoding.UTF8.GetByteCount(_markup) <= maximumSize;
        var markup = isUsable
            ? _markup
            : null;
        return Task.FromResult(markup);
    }

    public override Task<byte[]?> ReadPicture()
    {
        return Task.FromResult(_picture);
    }

    public override Task<string?> ReadText()
    {
        return Task.FromResult(_text);
    }
}
