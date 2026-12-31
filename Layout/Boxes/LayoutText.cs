using System.Collections.Immutable;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Layout.Inline;
using HyperText.Style;

namespace HyperText.Layout.Boxes;

internal sealed class LayoutText : LayoutNode
{
    // The part of this text after the first letter of the block, or null if the text was never cut
    private LayoutText? _rest;

    public LayoutTextKind Kind { get; }

    // The number of characters of the document before this text. It is zero, except after the first
    // letter of a block.
    public int SourceStart { get; private set; }

    // The text of the document, before "text-transform" and before the removal of spaces. It only
    // changes together with the tree.
    public string Text { get; set; }

    // The characters that have a place of their own in an SVG image. The text before them does not
    // influence their direction.
    public ImmutableArray<int> ChunkStarts { get; set; } = [];

    // The text of the block that contained this one in the last layout. The lines of that layout
    // are useful for the next one.
    public InlineContent? Content { get; set; }

    // Whether the letters never influence those of another element, for example by moving closer to
    // them. In Chromium, this is so for text in an SVG image if the font has another size than in
    // the style.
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

    // Everything after the first characters. The result stays the same object, so that the next
    // layout still finds its lines.
    public LayoutText FindRest(int start)
    {
        _rest ??= new LayoutText(Tree, Source, Style, "", Kind, PseudoElement);
        _rest.Text = Text[start..];
        _rest.SourceStart = start;
        return _rest;
    }
}
