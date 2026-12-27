using System.Collections.Immutable;
using Std.Html.Css.Selectors;
using Std.Html.Dom;
using Std.Html.Layout.Inline;
using Std.Html.Style;

namespace Std.Html.Layout.Boxes;

internal sealed class LayoutText : LayoutNode
{
    public LayoutTextKind Kind { get; }

    // The text of the document, before "text-transform" and before the removal of spaces. It only changes together with the tree.
    public string Text { get; set; }

    // The characters that have a place of their own in an SVG image. The text before them does not influence their direction.
    public ImmutableArray<int> ChunkStarts { get; set; } = [];

    // The text of the block that contained this one in the last layout. The lines of that layout are useful for the next one.
    public InlineContent? Content { get; set; }

    // Whether the letters never influence those of another element, for example by moving closer to them. In Chromium, this is so
    // for text in an SVG image if the font has another size than in the style.
    public bool HasOwnFont { get; set; }

    // Whether the painter draws a shape instead of the text.
    public bool IsSymbolMarker => IsTriangle || Kind is LayoutTextKind.Disc or LayoutTextKind.Circle or LayoutTextKind.Square;

    public bool IsTriangle => Kind is LayoutTextKind.OpenTriangle or LayoutTextKind.ClosedTriangle;

    public override bool IsInlineLevel => true;

    public LayoutText(
        LayoutTree tree,
        Node? source,
        ComputedStyle style,
        string text,
        LayoutTextKind kind = LayoutTextKind.Text,
        CssPseudoElement? pseudoElement = null)
        : base(tree, source, style, pseudoElement)
    {
        Text = text;
        Kind = kind;
    }
}
