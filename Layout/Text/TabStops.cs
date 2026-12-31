using HyperText.Css.Selectors;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Text;

// The places that a tab moves the text to: the multiples of a width.
internal readonly struct TabStops
{
    private readonly float _spaceWidth;
    private readonly bool _hasStops;

    // The distance between two places, or the width of a tab if there are not any.
    public float Width { get; }

    private TabStops(float width, bool hasStops, float spaceWidth)
    {
        Width = width;
        _hasStops = hasStops;
        _spaceWidth = spaceWidth;
    }

    // The font is that of the block, so that the text in all lines has the same places. The box of
    // a first letter has those of the text around it.
    public static TabStops Create(LayoutBlock block, ComputedStyle style)
    {
        var blockStyle = block is { PseudoElement: CssPseudoElement.FirstLetter, Parent: { } parent }
            ? parent.Style
            : block.Style;
        var spaceWidth = block.Tree.Fonts.GetTabSpaceWidth(blockStyle);
        var tabSize = style.Text.TabSize;
        var width = tabSize.Kind is StyleLengthKind.Number
            ? tabSize.Number * LetterSpacing.GetSpaceWidth(blockStyle, spaceWidth)
            : tabSize.Number;
        return width == 0
            ? new TabStops(LetterSpacing.GetLetterDistance(blockStyle), false, spaceWidth)
            : new TabStops(width, true, spaceWidth);
    }

    // The width of a tab at a position in the line
    public float GetWidth(LayoutUnit position)
    {
        if (!_hasStops)
        {
            return Width;
        }

        var offset = position.ToSingle() % Width;
        if (offset < 0)
        {
            offset += Width;
        }

        // A tab is at least half as wide as a space, so that it remains visible.
        var distance = Width - offset;
        return distance < _spaceWidth / 2
            ? distance + Width
            : distance;
    }
}
