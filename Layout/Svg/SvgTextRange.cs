using HyperText.Dom.Svg;

namespace HyperText.Layout.Svg;

// The characters of an element in an SVG text.
internal sealed class SvgTextRange
{
    public SvgTextSpan Span { get; }

    public int Start { get; }

    // The last character, which is a part of the range
    public int Last { get; }

    // Whether the attribute "textLength" makes the letters wider instead of the distances between
    // them.
    public bool ChangesGlyphs => Span.Element is SvgTextContentElement { LengthAdjustment: SvgLengthAdjustment.SpacingAndGlyphs };

    public SvgTextRange(SvgTextSpan span, int start, int last)
    {
        Span = span;
        Start = start;
        Last = last;
    }

    public bool Contains(int character)
    {
        return character >= Start && character <= Last;
    }
}
