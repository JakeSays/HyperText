using System.Collections.Generic;
using System.Numerics;
using HyperText.Css;
using HyperText.Dom.Svg;
using HyperText.Layout.Geometry;
using HyperText.Layout.Text;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Svg;

// The element "text", or one inside of it such as "tspan". Gradients and the like always relate to
// the whole text.
internal sealed class SvgTextSpan : SvgNode
{
    private readonly SvgScene _scene;

    public SvgText Text { get; }

    // The element around this one, or null for the element "text" itself
    public SvgTextSpan? ParentSpan { get; }

    public override SvgNode? OuterNode => ParentSpan ?? (SvgNode?)Parent;

    // The texts and the elements in the order of the document. The objects are of the types "Text"
    // and "SvgTextSpan".
    public List<object> Content { get; } = [];

    // How much larger the font is on the screen
    public float Scale { get; private set; } = 1;

    // The style with the font of the screen
    public ComputedStyle ScaledStyle { get; private set; }

    public FontMetrics Metrics => _scene.Tree.Fonts.GetMetrics(ScaledStyle);

    public override PaintRect? FillBounds => Text.FillBounds;

    public override PaintRect? StrokeBounds => Text.StrokeBounds;

    public SvgTextSpan(SvgScene scene, SvgText text, SvgElement element, ComputedStyle style, SvgTextSpan? parentSpan)
        : base(element, style, text.Viewport, text.Parent)
    {
        _scene = scene;
        Text = text;
        ParentSpan = parentSpan;
        ScaledStyle = style;
    }

    // Chooses the font for the screen. The property can demand that the size of the image does not
    // change the letters.
    public void SetScale(float scale, StyleDisplay display)
    {
        Scale = Style.Font.TextRendering is CssValueKeyword.Geometricprecision || scale <= 0 || !float.IsFinite(scale)
            ? 1
            : scale;
        ScaledStyle = _scene.Tree.Styles.CreateSvgText(Style, Scale, display);
    }

    // The rectangle around the visible parts of some letters, which start at zero on the baseline
    public PaintRect FindInk(ShapedText letters)
    {
        return _scene.Tree.Fonts.FindInkBounds(letters);
    }

    // The rectangle around the letters in this element, in contrast to that for effects, which
    // relate to the whole text
    public PaintRect FindOwnBounds()
    {
        var bounds = default(PaintRect);
        foreach (var fragment in Text.Fragments)
        {
            if (!IsAround(fragment.Span))
            {
                continue;
            }

            var fragmentBounds = fragment.FindBounds();
            bounds = bounds.IsEmpty
                ? fragmentBounds
                : bounds.Unite(fragmentBounds);
        }

        return bounds;
    }

    private bool IsAround(SvgTextSpan span)
    {
        for (var current = span; current is not null; current = current.ParentSpan)
        {
            if (current == this)
            {
                return true;
            }
        }

        return false;
    }

    // The element that defines the color of the lines below or above the text
    public SvgNode FindDecorationNode()
    {
        SvgNode node = this;
        while (node.Style.Decoration.TextDecorationLine is StyleTextLines.None)
        {
            if (node.OuterNode is not { } outerNode)
            {
                return this;
            }

            node = outerNode;
        }

        return node;
    }

    // The transformation belongs to the whole text.
    protected override Matrix3x2 FindTransform()
    {
        return Matrix3x2.Identity;
    }
}
