using System;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Positions;

namespace HyperText.Editing.Carets;

// Finds the place of the caret in the lines of a block.
internal sealed class LineCaretFinder
{
    private readonly FragmentLink _box;
    private readonly InlineContent _content;
    private readonly LayoutUnit _width;

    // The characters of an item in the text of its block, or null if the caret cannot be there, for
    // example beside generated content
    private readonly Func<LineItem, TextRange?> _findCharacters;

    public LineCaretFinder(FragmentLink box, InlineContent content, LayoutUnit width, Func<LineItem, TextRange?> findCharacters)
    {
        _box = box;
        _content = content;
        _width = width;
        _findCharacters = findCharacters;
    }

    // Within a line, the caret continues the character before it. This also decides between texts
    // with different directions.
    public CaretPlace? Find(int character, bool isLineEnd)
    {
        var lines = _box.Fragment.Lines;
        var line = 0;
        var before = default(FoundItem?);
        var after = default(FoundItem?);
        for (var i = 0; i < lines.Length; i++)
        {
            var item = lines[i];
            if (item.Kind is LineItemKind.Line)
            {
                line = i;
                continue;
            }

            if (_findCharacters(item) is not { } characters)
            {
                continue;
            }

            if (characters.Start < character && character <= characters.End && !item.IsLineBreak)
            {
                before = new FoundItem(line, i, characters);
            }
            else if (characters.Start >= character && (after is null || characters.Start < after.Value.Characters.Start))
            {
                after = new FoundItem(line, i, characters);
            }
        }

        if (before is null && after is null)
        {
            return FindLastPlace();
        }

        return CreatePlace(Choose(before, after, _box.Fragment, character, isLineEnd), character);
    }

    // The place for the first letter of a block that does not contain anything yet
    public static CaretPlace FindInEmptyBlock(FragmentLink box, LayoutNode node, LayoutUnit width)
    {
        var fragment = box.Fragment;
        var style = fragment.Style;
        var edges = fragment.Borders + fragment.ScrollbarRoom + fragment.Padding;
        var left = edges.Left;
        var right = fragment.Size.Width - edges.Right - width;
        var isAtRight = style.Text.TextAlign switch
        {
            CssValueKeyword.Right or CssValueKeyword.WebkitRight => true,
            CssValueKeyword.End => !style.Direction.IsRightToLeft,
            CssValueKeyword.Start => style.Direction.IsRightToLeft,
            _ => false,
        };
        if (style.Text.TextAlign is CssValueKeyword.Center or CssValueKeyword.WebkitCenter)
        {
            left = (left + right) / 2;
        }
        else if (isAtRight)
        {
            left = right;
        }

        var place = new PhysicalOffset(left, edges.Top);
        var rect = new PhysicalRect(place, new PhysicalSize(width, GetLineHeight(node)));
        return new CaretPlace(fragment, box.Offset, -1, rect, style, style.Direction.IsRightToLeft);
    }

    public static LayoutUnit GetLineHeight(LayoutNode node)
    {
        var metrics = node.Tree.Fonts.GetMetrics(node.Style);
        return metrics.Ascent + metrics.Descent;
    }

    private static FoundItem Choose(FoundItem? before, FoundItem? after, BoxFragment box, int character, bool isLineEnd)
    {
        if (before is not { } first)
        {
            return after!.Value;
        }

        if (after is not { } second || character < first.Characters.End || second.Characters.Start > character)
        {
            return first;
        }

        if (first.Line != second.Line)
        {
            return isLineEnd
                ? first
                : second;
        }

        // Beside an image, the caret is as high as the text.
        return box.Lines[first.Index].Kind is LineItemKind.Box && box.Lines[second.Index].Kind is LineItemKind.Text
            ? second
            : first;
    }

    // At the end of a full line, the caret would be outside of the message. As in Chrome, it covers
    // a part of the last letter there. In a box that scrolls, the line can be longer than the box.
    private static PhysicalRect KeepInside(PhysicalRect rect, BoxFragment box, PhysicalRect line)
    {
        var excess = box.Style.Direction.IsHorizontal
            ? rect.Right - LayoutUnit.Max(box.Size.Width, line.Right)
            : LayoutUnit.Zero;
        return excess > LayoutUnit.Zero && excess <= rect.Size.Width
            ? rect.Move(new PhysicalOffset(LayoutUnit.Zero - excess, LayoutUnit.Zero))
            : rect;
    }

    // After a line break at the end of preformatted text, the page does not have another line.
    private CaretPlace? FindLastPlace()
    {
        var lines = _box.Fragment.Lines;
        var line = 0;
        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i].Kind is LineItemKind.Line)
            {
                line = i;
            }
        }

        for (var i = lines.Length - 1; i > line; i--)
        {
            if (_findCharacters(lines[i]) is { } characters)
            {
                return CreatePlace(new FoundItem(line, i, characters), characters.End);
            }
        }

        return null;
    }

    private CaretPlace CreatePlace(FoundItem found, int character)
    {
        var fragment = _box.Fragment;
        var lineItem = fragment.Lines[found.Line];
        var item = fragment.Lines[found.Index];
        var isRightToLeft = item.IsRightToLeft;
        var isAtLeft = character <= found.Characters.Start != isRightToLeft;
        var isAtSide = character <= found.Characters.Start || character >= found.Characters.End;
        if (isAtSide && !item.IsLineBreak)
        {
            var side = new CaretSideFinder(fragment, found.Line, found.Index).Find(new ItemSide(item, isAtLeft));
            item = side.Item;
            isAtLeft = side.IsLeft;
            character = side.IsStart
                ? item.Characters.Start
                : item.Characters.End;
        }

        PhysicalRect rect;
        if (item.Kind is not LineItemKind.Text)
        {
            var left = isAtLeft
                ? item.Rect.Left
                : item.Rect.Right - _width;
            var metrics = _content.Fonts.GetMetrics(lineItem.Style);
            var top = lineItem.Rect.Top + lineItem.Baseline - metrics.Ascent;
            rect = new PhysicalRect(new PhysicalOffset(left, top), new PhysicalSize(_width, GetLineHeight(_content.Block)));
        }
        else
        {
            rect = FindTextPlace(item, character);
        }

        return new CaretPlace(_box, found.Line, KeepInside(rect, fragment, lineItem.Rect), item, character, isRightToLeft);
    }

    private PhysicalRect FindTextPlace(LineItem item, int character)
    {
        var direction = item.Style.Direction.LineDirection;
        var size = direction.ToLogical(item.Rect.Size);
        var place = item.IsRightToLeft && item.Shape is null
            ? size.Inline
            : LayoutUnit.Zero;
        if (item.Shape is { } shape)
        {
            place = shape.GetCaretPosition(character, _content.Text);
        }

        var rect = new LogicalRect(new LogicalOffset(place, LayoutUnit.Zero), new LogicalSize(_width, size.Block));
        return direction.ToPhysical(rect, item.Rect.Size).Move(item.Rect.Offset);
    }

    private readonly struct FoundItem
    {
        public int Line { get; }

        public int Index { get; }

        public TextRange Characters { get; }

        public FoundItem(int line, int index, TextRange characters)
        {
            Line = line;
            Index = index;
            Characters = characters;
        }
    }
}
