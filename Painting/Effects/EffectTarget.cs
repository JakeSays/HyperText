using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Painting.Backgrounds;
using HyperText.Painting.Geometry;
using HyperText.Style;

namespace HyperText.Painting.Effects;

// The place of an element whose look the properties "clip-path", "mask" and "filter" change. Boxes of HTML and shapes of SVG
// have different rules for that.
internal abstract class EffectTarget
{
    // The element, which references such as "url(#name)" relate to
    public Element Element { get; }

    public ComputedStyle Style { get; }

    // From CSS pixels to the current coordinates. For a box, they start at its corner.
    public abstract Matrix3x2 UserSpace { get; }

    // From the area of an image that is a mask to the current coordinates. The area always contains the zoom.
    public abstract Matrix3x2 MaskTransform { get; }

    // The area that a size of 100 % stands for, in CSS pixels
    public abstract PaintRect ReferenceBox { get; }

    // The same for filters, which also count everything that is visible outside of the box. It is relative to the place where the
    // filter starts.
    public abstract PaintRect FilterBox { get; }

    // The size in CSS pixels that percentages in a filter relate to
    public abstract Vector2 FilterViewport { get; }

    // The place where the coordinates of filters start
    public abstract Vector2 FilterOrigin { get; }

    // From CSS pixels in a filter to the current coordinates
    public abstract float FilterScale { get; }

    // The same for functions such as "blur()", whose lengths contain the zoom.
    public abstract float FunctionScale { get; }

    // The place of the border. That of a shape is the area with its lines.
    public abstract BackgroundArea BorderArea { get; }

    // Whether the element can have a reflection beside it, which inline elements cannot.
    public virtual bool AllowsReflection => false;

    // The targets for masks. Each line of an inline element has a mask of its own, while the first line decides about everything else.
    public virtual ImmutableArray<EffectTarget> MaskTargets => [this];

    protected EffectTarget(Element element, ComputedStyle style)
    {
        Element = element;
        Style = style;
    }

    // The same element for the property "backdrop-filter", which does not count anything outside of the box. As in Chrome, the property does not have
    // an effect in SVG, and the result is null.
    public virtual EffectTarget? FindBackdropTarget()
    {
        return null;
    }

    // The outline of a box such as "padding-box", in the current coordinates
    public abstract PaintPath FindBoxPath(CssValueKeyword box);

    // The outline of a function such as "circle()", in the current coordinates
    public abstract PaintPath FindShapePath(CssValue shape, CssValueKeyword box);

    // The places of an image that is a mask
    public abstract BackgroundArea FindMaskArea(BackgroundLayer layer);
}
