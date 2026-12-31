using System.Numerics;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Svg;

namespace HyperText.Painting.Svg;

// What the words "context-fill" and "context-stroke" stand for in a symbol or a copy: the colors of
// the element that displays it.
internal sealed class SvgContextPaints
{
    public SvgContextPaint Fill { get; }

    public SvgContextPaint Stroke { get; }

    // From the current coordinates to those of the element that displays the symbol. Gradients
    // relate to that element.
    public Matrix3x2 Transform { get; }

    public SvgContextPaints(SvgContextPaint fill, SvgContextPaint stroke, Matrix3x2 transform)
    {
        Fill = fill;
        Stroke = stroke;
        Transform = transform;
    }

    // The same colors for the content of an element with this transformation
    public SvgContextPaints Enter(Matrix3x2 transform)
    {
        return new SvgContextPaints(Fill, Stroke, transform * Transform);
    }

    // Replaces the two words by the paints that they stand for. The result is null outside of a
    // symbol.
    public static SvgContextPaint? Resolve(SvgNode node, CssValue paint, SvgContextPaints? context)
    {
        return paint switch
        {
            CssKeywordValue { Keyword: CssValueKeyword.ContextFill } => context?.Fill,
            CssKeywordValue { Keyword: CssValueKeyword.ContextStroke } => context?.Stroke,
            _ => new SvgContextPaint(node, paint),
        };
    }
}
