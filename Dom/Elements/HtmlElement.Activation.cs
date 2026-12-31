using HyperText.Dom.Events;
using HyperText.Dom.Forms;

namespace HyperText.Dom.Elements;

// What a click does.
public partial class HtmlElement
{
    // The class HtmlElement also stands for the "summary" element, which opens and closes the
    // details around it.
    internal override bool HasActivationBehavior => IsDetailsSummary;

    // Whether the element is the visible title of a "details" element.
    internal bool IsDetailsSummary => Tag is HtmlTag.Summary && Parent is DetailsElement details && details.FindChild(HtmlTag.Summary) == this;

    // The elements that do something themselves if the user clicks them. A label around them does
    // nothing then.
    internal bool IsInteractive => this switch
    {
        AnchorElement => HasAttribute(HtmlAttribute.Href),
        MediaElement media => media.HasControls,
        ImageElement => HasAttribute(HtmlAttribute.Usemap),
        InputElement input => input.FieldKind is not FieldKind.Hidden,
        ButtonElement or SelectElement or TextAreaElement or LabelElement or DetailsElement or EmbedElement or InlineFrameElement => true,
        _ => HasAttribute(HtmlAttribute.Tabindex),
    };

    // The user has clicked the element, or has pressed a key that stands for a click. The place
    // starts at the corner of the element. Forms submit it for images.
    internal void ClickByUser(double left, double top)
    {
        if (IsActuallyDisabled)
        {
            return;
        }

        var options = new PointerEventOptions
        {
            Bubbles = true,
            IsCancelable = true,
            IsComposed = true,
        };
        var click = new PointerEvent("click", options)
        {
            OffsetX = left,
            OffsetY = top,
        };
        DispatchTrustedEvent(click);
    }

    internal override void Activate(Event activatingEvent)
    {
        if (IsDetailsSummary && Parent is DetailsElement details && !IsOnInteractiveContent(activatingEvent, null))
        {
            details.IsOpen = !details.IsOpen;
        }
    }

    // Whether the click was inside of an element that has done something already, or inside of the
    // field of a label.
    private protected bool IsOnInteractiveContent(Event activatingEvent, HtmlElement? field)
    {
        for (var node = activatingEvent.OriginalTarget as Node; node is not null && node != this; node = node.ParentOrHost)
        {
            if (node is HtmlElement element && (element == field || element.IsInteractive))
            {
                return true;
            }
        }

        return false;
    }
}
