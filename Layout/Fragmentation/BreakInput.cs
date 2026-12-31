using HyperText.Layout.Columns;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Fragmentation;

// What the layout of a box needs besides its space if the page can end in it. The default value is
// for all other layouts.
internal readonly struct BreakInput
{
    // Where the box continues, or null at its start
    public BlockBreakToken? Token { get; }

    // The place for the break, if an earlier layout has found it.
    public EarlyBreak? EarlyBreak { get; }

    // The name of the page that a layout with breaks found before this one, or null
    public string? PageName { get; }

    // The way to the next element with "column-span: all", if it is in the box.
    public SpannerPath? SpannerPath { get; }

    // How much space was missing in a layout with breaks before this one, or null
    public LayoutUnit? SpaceShortage { get; }

    public BreakInput(
        BlockBreakToken? token,
        EarlyBreak? earlyBreak = null,
        string? pageName = null,
        SpannerPath? spannerPath = null,
        LayoutUnit? spaceShortage = null)
    {
        Token = token;
        EarlyBreak = earlyBreak;
        PageName = pageName;
        SpannerPath = spannerPath;
        SpaceShortage = spaceShortage;
    }
}
