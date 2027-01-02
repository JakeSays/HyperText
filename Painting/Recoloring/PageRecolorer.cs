using System.Collections.Generic;
using HyperText.Painting.Display;

namespace HyperText.Painting.Recoloring;

// Turns the finished display list of a light page into a dark one. Light backgrounds become dark,
// and text and lines follow the color behind them. Images stay the same, together with the text in
// front of them. The lists of unchanged blocks keep their dark version for the next page.
internal sealed class PageRecolorer
{
    // An animation can change a color in each picture. After so many of them, a new object replaces
    // this one with all of its old colors.
    private const int MaximumPageCount = 1000;

    private readonly DarkPalette _palette;
    private readonly Dictionary<PaintColor, Backdrop> _knownBackdrops = [];
    private int _pageCount;

    public DarkColors Colors { get; }

    // The number of screen pixels in a CSS pixel
    public float Scale { get; }

    public PageRecolorer(DarkPalette palette, float scale)
    {
        _palette = palette;
        Scale = scale;
        Colors = new DarkColors(palette);
    }

    // Whether the object is right for the next page.
    public bool IsUsable(DarkPalette palette, float scale)
    {
        return _pageCount < MaximumPageCount && Scale == scale && _palette.Equals(palette);
    }

    // The backdrops contain the colors for things that are drawn later, such as the caret.
    public DisplayList Convert(DisplayList list, out BackdropMap backdrops)
    {
        _pageCount++;
        var recolorer = new ListRecolorer(this, FindBackdrop(PaintColor.White), list.Entries.Length);
        foreach (var entry in list.Entries)
        {
            recolorer.Convert(entry);
        }

        backdrops = recolorer.Backdrops;
        return recolorer.CreateList(list);
    }

    // The backdrop for an opaque color of the message
    public Backdrop FindBackdrop(PaintColor original)
    {
        if (!_knownBackdrops.TryGetValue(original, out var backdrop))
        {
            backdrop = new Backdrop(Colors, original, Colors.DarkenBackground(original));
            _knownBackdrops.Add(original, backdrop);
        }

        return backdrop;
    }
}
