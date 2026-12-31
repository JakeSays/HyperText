using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Style;

namespace HyperText.Layout.Placements;

// The element that something on the page belongs to
internal readonly struct PlacementOwner
{
    public Element? Element { get; }

    // The name of a part with two colons, or null for the element itself
    public string? Part { get; }

    public ComputedStyle? Style { get; }

    public PlacementOwner(Element? element, string? part, ComputedStyle? style)
    {
        Element = element;
        Part = part;
        Style = style;
    }

    // The style can differ from that of the node, for example in the first line.
    public static PlacementOwner Create(LayoutNode node, ComputedStyle style)
    {
        if (node.Source is not Element element)
        {
            return new PlacementOwner(null, null, style);
        }

        // Form fields consist of boxes, and most of these have their own name. Some of these boxes
        // only exist for the layout.
        return node switch
        {
            LayoutContainer { PartName: { } name } => new PlacementOwner(element, $"::{name}", style),
            { PseudoElement: CssPseudoElement.InnerElement } => new PlacementOwner(null, null, style),
            { PseudoElement: { } pseudoElement } => new PlacementOwner(element, FindName(pseudoElement), style),
            _ => new PlacementOwner(element, null, style),
        };
    }

    // A text has the style of the next element around it. The style is that of the text.
    public static PlacementOwner CreateForText(LayoutNode node, ComputedStyle style)
    {
        for (var owner = node; owner is not null; owner = owner.Parent)
        {
            if (owner.Source is Dom.Element element)
            {
                // The box around the text of a form field only exists for the layout, but the text
                // itself belongs to the field.
                var result = Create(owner, style);
                return result.Element is null
                    ? new PlacementOwner(element, null, style)
                    : result;
            }
        }

        return new PlacementOwner(null, null, style);
    }

    public static string FindName(CssPseudoElement pseudoElement)
    {
        return $"::{CssPseudoElements.GetName(pseudoElement)}";
    }
}
