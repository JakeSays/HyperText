using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Style;
using HyperText.Ui.Common.Accessibility;
using HyperText.Ui.Common.Geometry;

namespace HyperText.Ui.Common.Html;

// Screen readers and similar programs
internal abstract partial class HtmlController
{
    public SpokenLabels SpokenLabels { get; set; } = new();

    // Whether the user can change the message.
    public virtual bool IsEditable => false;

    // The link, the scroll button or a similar element with the focus, or null
    public virtual StyleTarget? FocusedTarget => null;

    // Creates the elements from the last layout. The result is null before the first message.
    public AccessibleTree? CreateAccessibleTree()
    {
        return FindUpdatedPage() is { } page && ScrollMarks is { } marks
            ? AccessibleTreeBuilder.Build(page, marks, IsEditable)
            : null;
    }

    public static string GetLinkUri(Element link)
    {
        return GetUri(link);
    }

    // Does what a click on a link, a scroll button or a scroll mark does.
    public void ActivateTarget(StyleTarget target)
    {
        if (target.PseudoElement is null)
        {
            Activate(target.Element);
            return;
        }

        ActivatePart(target, true);
    }

    // Whether the user can go there with the keyboard.
    public virtual bool CanFocus(StyleTarget target)
    {
        return false;
    }

    // Puts the keyboard focus on a link, a scroll button or a similar element.
    public virtual void FocusTarget(StyleTarget target)
    {
    }

    // Whether the user can work with a form field.
    public virtual bool CanUseField(Element element)
    {
        return false;
    }

    // Replaces the text or the number in a form field as if the user had typed it.
    public virtual void ChangeFieldValue(Element field, string value)
    {
    }

    public virtual void ChooseOption(OptionElement option, OptionAction action)
    {
    }

    // Whether the popup of a list is visible.
    public virtual bool IsListOpen(Element list)
    {
        return false;
    }

    // Opens or closes the popup of a list.
    public virtual void ToggleList(Element list)
    {
    }

    // Opens or closes an element "details".
    public virtual void ToggleDetails(Element element)
    {
    }

    // Replaces the whole message with a plain text.
    public virtual void ReplaceText(string text)
    {
    }

    // Scrolls until the user can see a part of the page. The node is the innermost box around it.
    public void ShowPageArea(LayoutNode? node, PaintRect area)
    {
        ShowPlace(node, FindBounds(area));
    }

    // The place of a part of the page in the control
    public ViewRect FindBounds(PaintRect area)
    {
        return FindBounds(area.ToPhysicalRect());
    }
}
