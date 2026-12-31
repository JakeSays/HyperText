using HyperText.Style;

namespace HyperText.Layout.Boxes;

// The part of the last tree that belongs to an element. If nothing in the element has changed, it
// moves to the next tree together with its content and all cached results. The other properties are
// everything outside of the element that the content depends on.
internal sealed class KeptNode : ElementLayoutData
{
    public LayoutNode Node { get; }

    // The number of the element in its list, or null if it is not an item
    public int? ItemNumber { get; }

    // Whether quotation marks are in the element. They depend on the number of open quotes.
    public bool HasQuotationMarks { get; }

    public int QuoteDepthBefore { get; }

    public int QuoteDepthAfter { get; }

    // Whether the element is at the start of a block with a style for its first letter or its first
    // line. The element depends on this style and on its place, so it always has to become new.
    public bool IsInFirstLine { get; }

    // Whether ruby annotations or emphasis marks are in the element. The lines of the whole
    // document make room for them.
    public bool HasAnnotations { get; }

    public KeptNode(
        LayoutNode node,
        int? itemNumber,
        bool hasQuotationMarks,
        int quoteDepthBefore,
        int quoteDepthAfter,
        bool isInFirstLine,
        bool hasAnnotations)
    {
        HasAnnotations = hasAnnotations;
        IsInFirstLine = isInFirstLine;
        Node = node;
        ItemNumber = itemNumber;
        HasQuotationMarks = hasQuotationMarks;
        QuoteDepthBefore = quoteDepthBefore;
        QuoteDepthAfter = quoteDepthAfter;
    }
}
