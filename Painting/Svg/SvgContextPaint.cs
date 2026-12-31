using HyperText.Css.Values;
using HyperText.Layout.Svg;

namespace HyperText.Painting.Svg;

// A value of the property "fill" or "stroke", with the element that it relates to
internal sealed class SvgContextPaint
{
    public SvgNode Node { get; }

    public CssValue Value { get; }

    public SvgContextPaint(SvgNode node, CssValue value)
    {
        Node = node;
        Value = value;
    }
}
