using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Editing.Content;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Positions;

namespace HyperText.Editing.Carets;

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
                return FindInEmptyBlock(_tree.FindBlock(container));
            }
        }

        if (_text.FindPosition(position) is not { } place || place.Part >= _text.Parts.Count)
        {
            return null;
        }

        var part = _text.FindPart(place);
        if (part.Content is not { } content)
        {
            return FindBeside(part.Node, place.Offset == 0);
        }

        return FindBox(_root, content.Block) is { } box
            ? new LineCaretFinder(box, content, _width, FindCharacters).Find(part.FindRange(place.Offset, place.Offset).Start, caret.IsLineEnd)
            : null;
    }

    // The place of an element on the page, for example of a picture. The result is null if the
    // element does not have a box.
    public PhysicalRect? FindArea(Element element)
    {
        return _text.FindBox(element) is { } node && FindBox(_root, node) is { } box
            ? new PhysicalRect(box.Offset, box.Fragment.Size)
            : null;
    }

    // Goes from the page to a box. The result is null if the box is not on the page.
    public static FragmentLink? FindBox(BoxFragment root, LayoutNode target)
    {
        var path = new HashSet<LayoutNode>();
        for (var node = target; node is not null; node = node.Parent)
        {
            path.Add(node);
        }

        var current = new FragmentLink(root, default);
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

        if (box.Fragment.Node is not LayoutReplaced { Children.Count: > 0 } image)
        {
            return null;
        }

        foreach (var foreignBox in image.Tree.ForeignBoxes)
        {
            if (path.Contains(foreignBox.Fragment.Node) && foreignBox.Image == image)
            {
                return new FragmentLink(foreignBox.Fragment, box.Offset + foreignBox.FindDistance(foreignBox.Offset));
            }
        }

        return null;
    }

    // A place at the left or at the right of a box, for example of a horizontal line
    private CaretPlace? FindBeside(Node node, bool isBefore)
    {
        if (_text.FindBox(node) is not { } layoutNode || FindBox(_root, layoutNode) is not { } box)
        {
            return null;
        }

        var size = box.Fragment.Size;
        var style = box.Fragment.Style;
        var isLeft = isBefore != style.Direction.IsRightToLeft;
        var left = isLeft
            ? LayoutUnit.Zero
            : LayoutUnit.Max(LayoutUnit.Zero, size.Width - _width);
        var height = LayoutUnit.Max(size.Height, LineCaretFinder.GetLineHeight(layoutNode));
        var top = (size.Height - height) / 2;
        var rect = new PhysicalRect(new PhysicalOffset(left, top), new PhysicalSize(_width, height));
        return new CaretPlace(box.Fragment, box.Offset, -1, rect, style, style.Direction.IsRightToLeft);
    }

    private CaretPlace? FindInEmptyBlock(Element element)
    {
        return _text.FindBox(element) is { } layoutNode && FindBox(_root, layoutNode) is { } box
            ? LineCaretFinder.FindInEmptyBlock(box, layoutNode, _width)
            : null;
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
        return !parts.IsEmpty && _text.Parts[parts.Start] is { Content: not null } part && part.Node == source
            ? part.FindRange(0, 1)
            : null;
    }
}
