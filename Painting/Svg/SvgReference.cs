using Std.Html.Dom.Svg;

namespace Std.Html.Painting.Svg;

// An element that something else refers to, such as a gradient or a filter
internal readonly struct SvgReference<TElement>
    where TElement : SvgElement
{
    public TElement Element { get; }

    // The scene of the document with the element, which can be another file
    public SvgScene Scene { get; }

    public SvgReference(TElement element, SvgScene scene)
    {
        Element = element;
        Scene = scene;
    }
}
