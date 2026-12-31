using System;
using System.Numerics;
using HyperText.Layout.Positions;
using HyperText.Painting.Display;

namespace HyperText.Painting.Pages;

// The colors of marked texts. They are drawn on top of the page, so they have to be partly
// transparent.
internal sealed class MarkColors
{
    // The usual red in all applications. It is visible on light and on dark backgrounds.
    private static readonly PaintColor Misspelling = new(new Vector3(0.9f, 0.15f, 0.15f), 1);

    public PaintColor Selection { get; }

    public PaintColor Match { get; }

    public PaintColor CurrentMatch { get; }

    // The color of the caret, and of the line below unconfirmed text
    public PaintColor Caret { get; }

    public MarkColors(PaintColor selection, PaintColor match, PaintColor currentMatch, PaintColor caret)
    {
        Selection = selection;
        Match = match;
        CurrentMatch = currentMatch;
        Caret = caret;
    }

    public PaintColor GetColor(MarkKind kind)
    {
        return kind switch
        {
            MarkKind.Match => Match,
            MarkKind.CurrentMatch => CurrentMatch,
            MarkKind.Misspelling => Misspelling,
            MarkKind.Selection => Selection,
            MarkKind.Caret => Caret,
            MarkKind.Composition => Caret,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind is not defined."),
        };
    }
}
