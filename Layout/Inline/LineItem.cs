using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Inline;

// A part of a finished line. The items of a block are in one list, in the order from the left to
// the right. The content of an item directly follows it.
internal readonly struct LineItem
{
    public LineItemKind Kind { get; }

    // The place in the block
    public PhysicalRect Rect { get; }

    public LayoutNode Node { get; }

    public ComputedStyle Style { get; }

    // The glyphs of a text. A line break does not have any.
    public ShapedText? Shape { get; }

    // The characters in the text of the block
    public TextRange Characters { get; }

    // The direction of a text or box. Even numbers stand for text from left to right.
    public byte BidiLevel { get; }

    public bool IsRightToLeft => (BidiLevel & 1) != 0;

    // Whether this is a character that ends the line, for example that of the element "br".
    public bool IsLineBreak { get; }

    public string? GeneratedText { get; }

    public BoxFragment? Box { get; }

    // The baseline of a line, from its top.
    public LayoutUnit Baseline { get; }

    // Whether an ellipsis replaces the item.
    public bool IsHidden { get; }

    // Whether this is a line that only consists of a block.
    public bool IsBlockInInline { get; }

    // Whether this is a line with a height of zero, because nothing in it matters.
    public bool IsEmptyLine { get; }

    // Whether this is a line with another style than that of its block, because of "::first-line".
    public bool HasOwnStyle { get; }

    // Whether this is a line with spaces that hang over its end. Nobody has to scroll to see them.
    public bool HasHangingSpaces { get; }

    // The distance of emphasis marks from the upper and the lower edge of a text
    public LineMetrics MarkDistance { get; }

    // How many of the next items are inside of this one.
    public int DescendantCount { get; }

    // A line, or annotations in it
    public LineItem(LineItemKind kind, PhysicalRect rect, LineFragment line, int descendantCount)
    {
        Kind = kind;
        IsBlockInInline = line.BlockInInline is not null;
        IsEmptyLine = line.IsEmpty;
        HasOwnStyle = line.Style != ((line.Node as LayoutBox)?.OriginalStyle ?? line.Node.Style);
        HasHangingSpaces = line.HasHangingSpaces;
        Rect = rect;
        Node = line.Node;
        Style = line.Style;
        Baseline = line.IsEmpty
            ? LayoutUnit.Zero
            : line.Metrics.Ascent;
        DescendantCount = descendantCount;
    }

    public LineItem(PhysicalRect rect, LineChild child, BoxFragment box, int descendantCount)
    {
        Kind = LineItemKind.Box;
        IsHidden = child.IsHidden;
        BidiLevel = child.BidiLevel ?? 0;
        Rect = rect;
        Node = box.Node;
        Style = box.Style;
        Box = box;
        DescendantCount = descendantCount;
    }

    // A text
    public LineItem(PhysicalRect rect, LineChild child)
    {
        Kind = child.GeneratedText is null
            ? LineItemKind.Text
            : LineItemKind.GeneratedText;
        Rect = rect;
        Node = child.EllipsisBlock ?? child.Item!.Node;
        Style = child.EllipsisStyle ?? child.Item!.Style;
        Shape = child.Shape;
        Characters = child.Characters;
        IsLineBreak = child.Item is { IsForcedBreak: true };
        BidiLevel = child.BidiLevel ?? 0;
        GeneratedText = child.GeneratedText;
        IsHidden = child.IsHidden;
        MarkDistance = child.MarkDistance;
    }

    // The same item with other colors
    public LineItem(LineItem other, ComputedStyle style)
    {
        this = other;
        Style = style;
    }

    // The same item after the user has scrolled the block
    public LineItem(LineItem other, PhysicalOffset distance)
    {
        this = other;
        Rect = other.Rect.Move(distance);
    }

    // The same item after other content before it has changed. The block can be a new object, too.
    public LineItem(LineItem other, PhysicalOffset distance, int textDistance, LayoutBlock block)
    {
        this = other;
        Rect = other.Rect.Move(distance);
        if (Kind is LineItemKind.Line or LineItemKind.Annotation)
        {
            Node = block;
            Style = block.Style;
        }
        else if (Kind is LineItemKind.Text && textDistance != 0)
        {
            Characters = new TextRange(Characters.Start + textDistance, Characters.End + textDistance);
            Shape = Shape?.Move(textDistance);
        }
    }

    public override string ToString()
    {
        return $"{Kind} {Rect}";
    }
}
