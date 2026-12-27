using System.Collections.Generic;
using Std.Html.Css;
using Std.Html.Dom;
using Std.Html.Editing.Content;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Inline;
using Std.Html.Layout.Positions;

namespace Std.Html.Editing.Carets;

// Finds the place of a position on a finished page.
internal sealed class CaretFinder
{
    private readonly ContentTree _tree;
    private readonly PageText _text;
    private readonly BoxFragment _root;
    private readonly LayoutUnit _width;

    // The width of the caret is in pixels of the screen.
    public CaretFinder(ContentTree tree, PageText text, BoxFragment root, float width)
    {
        _tree = tree;
        _text = text;
        _root = root;
        _width = LayoutUnit.FromPixels(width);
    }

    // The result is null if the position is not on the page, for example in hidden content.
    public CaretPlace? Find(CaretPosition caret)
    {
        var position = caret.Position;
        if (position.Node is ContainerNode container)
        {
            var after = StructureEditor.FindChild(container, position.Offset);
            if (after is not null && _tree.Classify(after) is ContentKind.BlockSymbol)
            {
                return FindBeside(after, true);
            }

            var before = after is null
                ? container.LastChild
                : after.PreviousSibling;
            if (before is not null && _tree.Classify(before) is ContentKind.BlockSymbol)
            {
                return FindBeside(before, false);
            }

            if (_text.FindParts(container).IsEmpty)
            {
                return FindEmptyBlock(_tree.FindBlock(container));
            }
        }

        if (_text.FindPosition(position) is not { } place || place.Part >= _text.Parts.Count)
        {
            return null;
        }

        var part = _text.Parts[place.Part];
        if (part.Content is not { } content)
        {
            return FindBeside(part.Node, place.Offset == 0);
        }

        return FindBox(content.Block) is { } box
            ? FindInLines(box, content, part.FindRange(place.Offset, place.Offset).Start, caret.IsLineEnd)
            : null;
    }

    // The place of an element on the page, for example of a picture. The result is null if the element does not have a box.
    public PhysicalRect? FindArea(Element element)
    {
        return _text.FindBox(element) is { } node && FindBox(node) is { } box
            ? new PhysicalRect(box.Offset, box.Fragment.Size)
            : null;
    }

    // Goes from the page to a box. The result is null if the box is not on the page.
    private FragmentLink? FindBox(LayoutNode target)
    {
        var path = new HashSet<LayoutNode>();
        for (var node = target; node is not null; node = node.Parent)
        {
            path.Add(node);
        }

        var current = new FragmentLink(_root, default);
        while (current.Fragment.Node != target)
        {
            if (FindNextBox(current, path) is not { } next)
            {
                return null;
            }

            current = next;
        }

        return current;
    }

    private static FragmentLink? FindNextBox(FragmentLink box, HashSet<LayoutNode> path)
    {
        foreach (var child in box.Fragment.Children)
        {
            if (path.Contains(child.Fragment.Node))
            {
                return new FragmentLink(child.Fragment, box.Offset + child.Offset);
            }
        }

        foreach (var item in box.Fragment.Lines)
        {
            if (item.Box is { IsInlineBox: false } atomicBox && path.Contains(atomicBox.Node))
            {
                return new FragmentLink(atomicBox, box.Offset + item.Rect.Offset);
            }
        }

        return null;
    }

    // A place at the left or at the right of a box, for example of a horizontal line
    private CaretPlace? FindBeside(Node node, bool isBefore)
    {
        if (_text.FindBox(node) is not { } layoutNode || FindBox(layoutNode) is not { } box)
        {
            return null;
        }

        var size = box.Fragment.Size;
        var style = box.Fragment.Style;
        var isLeft = isBefore != style.Direction.IsRightToLeft;
        var left = isLeft
            ? LayoutUnit.Zero
            : LayoutUnit.Max(LayoutUnit.Zero, size.Width - _width);
        var height = LayoutUnit.Max(size.Height, GetLineHeight(layoutNode));
        var top = (size.Height - height) / 2;
        var rect = new PhysicalRect(new PhysicalOffset(left, top), new PhysicalSize(_width, height));
        return new CaretPlace(box.Fragment, box.Offset, -1, rect, style, style.Direction.IsRightToLeft);
    }

    // The place for the first letter of a block that does not contain anything yet
    private CaretPlace? FindEmptyBlock(Element element)
    {
        if (_text.FindBox(element) is not { } layoutNode || FindBox(layoutNode) is not { } box)
        {
            return null;
        }

        var fragment = box.Fragment;
        var style = fragment.Style;
        var left = fragment.Borders.Left + fragment.Padding.Left;
        var right = fragment.Size.Width - fragment.Borders.Right - fragment.Padding.Right - _width;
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

        var place = new PhysicalOffset(left, fragment.Borders.Top + fragment.Padding.Top);
        var rect = new PhysicalRect(place, new PhysicalSize(_width, GetLineHeight(layoutNode)));
        return new CaretPlace(fragment, box.Offset, -1, rect, style, style.Direction.IsRightToLeft);
    }

    private static LayoutUnit GetLineHeight(LayoutNode node)
    {
        var metrics = node.Tree.Fonts.GetMetrics(node.Style);
        return metrics.Ascent + metrics.Descent;
    }

    // Within a line, the caret continues the character before it. This also decides between texts with different directions.
    private CaretPlace? FindInLines(FragmentLink box, InlineContent content, int character, bool isLineEnd)
    {
        var lines = box.Fragment.Lines;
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

            if (FindCharacters(item) is not { } characters)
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
            return FindLastPlace(box, content);
        }

        var found = Choose(before, after, box.Fragment, character, isLineEnd);
        return CreatePlace(box, content, found, character);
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

    // After a line break at the end of preformatted text, the page does not have another line.
    private CaretPlace? FindLastPlace(FragmentLink box, InlineContent content)
    {
        var lines = box.Fragment.Lines;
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
            if (FindCharacters(lines[i]) is { } characters)
            {
                return CreatePlace(box, content, new FoundItem(line, i, characters), characters.End);
            }
        }

        return null;
    }

    // The characters of an item in the text of its block, or null for generated content
    private TextRange? FindCharacters(LineItem item)
    {
        if (item.Kind is LineItemKind.Text)
        {
            return item.Node is { Source: not null, PseudoElement: null }
                ? item.Characters
                : null;
        }

        if (item is not { Kind: LineItemKind.Box, Box.IsInlineBox: false, Node.Source: { } source })
        {
            return null;
        }

        var parts = _text.FindParts(source);
        return parts.End == parts.Start + 1 && _text.Parts[parts.Start] is { Content: not null } part && part.Node == source
            ? part.FindRange(0, 1)
            : null;
    }

    private CaretPlace CreatePlace(FragmentLink box, InlineContent content, FoundItem found, int character)
    {
        var lineItem = box.Fragment.Lines[found.Line];
        var item = box.Fragment.Lines[found.Index];
        var isRightToLeft = item.IsRightToLeft;
        var isAtLeft = character <= found.Characters.Start != isRightToLeft;
        var isAtSide = character <= found.Characters.Start || character >= found.Characters.End;
        if (isAtSide && !item.IsLineBreak)
        {
            var side = new CaretSideFinder(box.Fragment, found.Line).Find(new ItemSide(item, isAtLeft));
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
            var metrics = content.Fonts.GetMetrics(lineItem.Style);
            var top = lineItem.Rect.Top + lineItem.Baseline - metrics.Ascent;
            rect = new PhysicalRect(new PhysicalOffset(left, top), new PhysicalSize(_width, GetLineHeight(content.Block)));
        }
        else
        {
            rect = FindTextPlace(item, content.Text, character);
        }

        return new CaretPlace(box.Fragment, box.Offset, found.Line, KeepInside(rect, box.Fragment), item.Style, isRightToLeft);
    }

    private PhysicalRect FindTextPlace(LineItem item, string text, int character)
    {
        var direction = item.Style.Direction.LineDirection;
        var size = direction.ToLogical(item.Rect.Size);
        var place = item.IsRightToLeft && item.Shape is null
            ? size.Inline
            : LayoutUnit.Zero;
        if (item.Shape is { } shape)
        {
            place = shape.GetCaretPosition(character, text);
        }

        var rect = new LogicalRect(new LogicalOffset(place, LayoutUnit.Zero), new LogicalSize(_width, size.Block));
        return direction.ToPhysical(rect, item.Rect.Size).Move(item.Rect.Offset);
    }

    // At the end of a full line, the caret would be outside of the message.
    private static PhysicalRect KeepInside(PhysicalRect rect, BoxFragment box)
    {
        var excess = box.Style.Direction.IsHorizontal
            ? rect.Right - box.Size.Width
            : LayoutUnit.Zero;
        return excess > LayoutUnit.Zero && excess <= rect.Size.Width
            ? rect.Move(new PhysicalOffset(LayoutUnit.Zero - excess, LayoutUnit.Zero))
            : rect;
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
