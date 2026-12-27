using System.Collections.Immutable;
using Std.Html.Css.Selectors;
using Std.Html.Dom;
using Std.Html.Style.Values;

namespace Std.Html.Style;

// What the style engine keeps on an element.
internal sealed class ElementStyle : NodeRenderingData
{
    public ComputedStyle Style { get; }

    // The style that a box inside of the element relates to. It is another one than that of the element for
    // "display: contents".
    public ComputedStyle LayoutStyle { get; }

    // The styles of parts such as "::before", if a style sheet contains rules for them.
    public ImmutableArray<PseudoElementStyle> PseudoElements { get; }

    // The results of the layout. They disappear together with the style.
    public ElementLayoutData? LayoutData { get; set; }

    public ElementStyle(ComputedStyle style, ComputedStyle layoutStyle, ImmutableArray<PseudoElementStyle> pseudoElements)
    {
        Style = style;
        LayoutStyle = layoutStyle;
        PseudoElements = pseudoElements;
    }

    // Tells the layout that a node has changed, and therefore everything around it.
    public static void InvalidateLayout(Node? start)
    {
        for (var node = start; node is not null; node = node.ParentOrHost)
        {
            if (node.RenderingData is ElementStyle { LayoutData: { } data })
            {
                data.IsOutdated = true;
            }
        }
    }

    public ComputedStyle? FindPseudoElement(CssPseudoElement pseudoElement)
    {
        foreach (var item in PseudoElements)
        {
            if (item.PseudoElement == pseudoElement)
            {
                return item.Style;
            }
        }

        return null;
    }

    // The style of a part of a form field, such as "-webkit-slider-thumb"
    public ComputedStyle? FindInnerElement(string name)
    {
        foreach (var item in PseudoElements)
        {
            if (item.PseudoElement is CssPseudoElement.InnerElement && item.Name == name)
            {
                return item.Style;
            }
        }

        return null;
    }

    public StyleChange Compare(ElementStyle other)
    {
        return PseudoElementStyle.AreEqual(PseudoElements, other.PseudoElements)
            ? Style.Compare(other.Style)
            : StyleChange.Layout;
    }
}
