using System.Text;
using HyperText.Dom.Geometry;
using HyperText.Dom.Uris;

namespace HyperText.Dom.Svg;

// The part of an SVG file that a URI selects, for example "shapes.svg#part" or
// "shapes.svg#svgView(viewBox(0 0 10 10))".
internal sealed class SvgView
{
    private const string FunctionName = "svgView";

    // The element that matches ":target", or null
    public Element? Target { get; }

    // The next three replace the attributes of the root element. A value is null if the attribute
    // stays in effect.
    public DomRectangle? ViewBox { get; }

    public SvgAspectRatio? AspectRatio { get; }

    public SvgTransform? Transform { get; }

    private SvgView(Element? target, DomRectangle? viewBox = null, SvgAspectRatio? aspectRatio = null, SvgTransform? transform = null)
    {
        Target = target;
        ViewBox = viewBox;
        AspectRatio = aspectRatio;
        Transform = transform;
    }

    // The fragment is the text after the number sign. The result is null if it does not select
    // anything.
    public static SvgView? Find(SvgRootElement root, string fragment)
    {
        const string AspectRatioAttribute = "preserveAspectRatio";
        var text = Encoding.UTF8.GetString(PercentEncoder.Decode(Encoding.UTF8.GetBytes(fragment)));
        var target = root.FindReferencedElement(text);
        if (Parse(text, target) is { } view)
        {
            return view;
        }

        if (target is not SvgViewElement element)
        {
            return target is null
                ? null
                : new SvgView(target);
        }

        SvgAspectRatio? aspectRatio = element.HasAttribute(AspectRatioAttribute)
            ? element.AspectRatio
            : null;
        return new SvgView(target, element.ViewBox, aspectRatio);
    }

    // Reads a view that the URI itself defines. As in Chrome, the text after the last parenthesis
    // does not matter.
    private static SvgView? Parse(string text, Element? target)
    {
        var reader = new SvgReader(text);
        if (reader.ReadLetters() is not FunctionName || !reader.ReadParentheses(out var content))
        {
            return null;
        }

        DomRectangle? viewBox = null;
        SvgAspectRatio? aspectRatio = null;
        SvgTransform? transform = null;
        var parts = new SvgReader(content);
        parts.SkipSpaces();
        while (!parts.IsAtEnd)
        {
            var name = parts.ReadLetters();
            if (!parts.ReadParentheses(out var argument))
            {
                return null;
            }

            switch (name)
            {
                case "viewBox":
                    viewBox = SvgValues.ParseRectangle(argument.ToString());
                    if (viewBox is null)
                    {
                        return null;
                    }

                    break;
                case "preserveAspectRatio":
                    aspectRatio = SvgAspectRatio.Parse(argument.ToString());
                    if (aspectRatio is null)
                    {
                        return null;
                    }

                    break;
                case "transform":
                    if (SvgTransform.ParseList(argument.ToString()) is not { } transforms)
                    {
                        return null;
                    }

                    transform = SvgTransform.Combine(transforms);
                    break;
                case "viewTarget":
                case "zoomAndPan":
                    // Neither of them changes a picture.
                    break;
                default:
                    return null;
            }

            parts.SkipSpaces();
            parts.SkipCharacter(';');
            parts.SkipSpaces();
        }

        return new SvgView(target, viewBox, aspectRatio, transform);
    }
}
