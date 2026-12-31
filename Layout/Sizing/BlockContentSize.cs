using System;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Sizing;

// The height that the content of a box needs. It is usually known already. Otherwise, a function
// computes it on demand, which can be expensive.
internal readonly struct BlockContentSize
{
    private readonly Func<ContentSizeKind, LayoutUnit>? _measure;
    private readonly LayoutUnit _contentSize;
    private readonly LayoutUnit _intrinsicSize;

    // The first size can come from the aspect ratio of the box, and the second one never does.
    public BlockContentSize(LayoutUnit contentSize, LayoutUnit intrinsicSize)
    {
        _contentSize = contentSize;
        _intrinsicSize = intrinsicSize;
    }

    public BlockContentSize(Func<ContentSizeKind, LayoutUnit> measure)
    {
        _measure = measure;
    }

    public LayoutUnit Measure(ContentSizeKind kind)
    {
        if (_measure is not null)
        {
            return _measure(kind);
        }

        return kind switch
        {
            ContentSizeKind.Content => _contentSize,
            ContentSizeKind.Intrinsic => _intrinsicSize,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind is not defined."),
        };
    }
}
