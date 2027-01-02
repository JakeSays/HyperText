using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Painting.Pages;

namespace HyperText.Ui.Common.Viewer;

// Opening and closing the elements "details"
internal sealed partial class ViewerController
{
    // The closest link, title, or label of a field around the place
    private protected override Element? FindActiveElement(PageHit hit)
    {
        for (Node? node = hit.Element; node is not null; node = node.GetComposedParent())
        {
            if (IsLink(node) || node is HtmlElement { IsDetailsSummary: true } || (InputEnabled && node is LabelElement { Control: not null }))
            {
                return (Element)node;
            }

            if (node is DetailsElement { HasSummary: false } details && IsInUsualTitle(hit.Node, details))
            {
                return details;
            }
        }

        return null;
    }

    private protected override bool AllowsSelection(Element pressedElement)
    {
        return FocusStops.IsDetailsTitle(pressedElement) || pressedElement is LabelElement;
    }

    private protected override void Activate(Element element)
    {
        if (FocusStops.IsDetailsTitle(element))
        {
            ToggleDetails(element);
        }
        else if (element is LabelElement || CanUseField(element))
        {
            ClickElement((HtmlElement)element, 0, 0);
        }
        else
        {
            base.Activate(element);
        }
    }

    // The argument is the element itself or its title.
    internal override void ToggleDetails(Element element)
    {
        if ((element as DetailsElement ?? element.Parent as DetailsElement) is { } details)
        {
            details.IsOpen = !details.IsOpen;
            UpdatePage();
        }
    }

    private protected override void Reveal(Element target)
    {
        if (HiddenContent.Reveal(target))
        {
            UpdatePage();
        }
    }

    // Whether the text belongs to the title that appears if the document does not contain one.
    private static bool IsInUsualTitle(LayoutNode? node, DetailsElement details)
    {
        while (node is not null && node.Source != details)
        {
            node = node.Parent;
        }

        return node?.PseudoElement is CssPseudoElement.InnerElement;
    }
}
