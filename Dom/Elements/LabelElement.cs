using HyperText.Dom.Events;

namespace HyperText.Dom.Elements;

public sealed partial class LabelElement
{
    /// <summary>The form of the element that the label belongs to, or null.</summary>
    public FormElement? Form => (Control as FormFieldElement)?.Form;

    /// <summary>
    /// The element that the label belongs to, or null. If the <c>for</c> attribute is missing, this is the first form field
    /// inside of the label.
    /// </summary>
    public HtmlElement? Control
    {
        get
        {
            if (GetAttribute(HtmlAttribute.For) is { } id)
            {
                return FindReferencedElement(id) is HtmlElement { IsLabelable: true } target
                    ? target
                    : null;
            }

            foreach (var node in Descendants)
            {
                if (node is HtmlElement { IsLabelable: true } inner)
                {
                    return inner;
                }
            }

            return null;
        }
    }

    internal override bool HasActivationBehavior => true;

    // A click on the label counts as a click on its field.
    internal override void Activate(Event activatingEvent)
    {
        if (Control is { IsActuallyDisabled: false } control && !IsOnInteractiveContent(activatingEvent, control))
        {
            control.Focus();
            control.Click();
        }
    }
}
