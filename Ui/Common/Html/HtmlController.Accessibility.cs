using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Style;
using HyperText.Ui.Common.Accessibility;
using HyperText.Ui.Common.Geometry;

namespace HyperText.Ui.Common.Html;

// Screen readers and similar programs
public abstract partial class HtmlController
{
    internal SpokenLabels SpokenLabels { get; set; } = new();

    // Whether the user can change the message.
    internal virtual bool IsEditable => false;

    // The link, the scroll button or a similar element with the focus, or null
    internal virtual StyleTarget? FocusedTarget => null;

    // Creates the elements from the last layout. The result is null before the first message.
    internal AccessibleTree? CreateAccessibleTree()
    {
        return FindUpdatedPage() is { } page && ScrollMarks is { } marks
            ? AccessibleTreeBuilder.Build(page, marks, IsEditable)
            : null;
    }

    internal static string GetLinkUri(Element link)
    {
        return GetUri(link);
    }

    // Does what a click on a link, a scroll button or a scroll mark does.
    internal void ActivateTarget(StyleTarget target)
    {
        if (target.PseudoElement is null)
        {
            Activate(target.Element);
            return;
        }

        ActivatePart(target, true);
    }

    // Whether the user can go there with the keyboard.
    internal virtual bool CanFocus(StyleTarget target)
    {
        return false;
    }

    // Puts the keyboard focus on a link, a scroll button or a similar element.
    internal virtual void FocusTarget(StyleTarget target)
    {
    }

    // Whether the user can work with a form field.
    internal virtual bool CanUseField(Element element)
    {
        return false;
    }

    // Replaces the text or the number in a form field as if the user had typed it.
    internal virtual void ChangeFieldValue(Element field, string value)
    {
    }

    internal virtual void ChooseOption(OptionElement option, OptionAction action)
    {
    }

    // Whether the popup of a list is visible.
    internal virtual bool IsListOpen(Element list)
    {
        return false;
    }

    // Opens or closes the popup of a list.
    internal virtual void ToggleList(Element list)
    {
    }

    // Opens or closes an element "details".
    internal virtual void ToggleDetails(Element element)
    {
    }

    // Replaces the whole message with a plain text.
    internal virtual void ReplaceText(string text)
    {
    }

    // Scrolls until the user can see a part of the page. The node is the innermost box around it.
    internal void ShowPageArea(LayoutNode? node, PaintRect area)
    {
        ShowPlace(node, FindBounds(area));
    }

    // The place of a part of the page in the control
    internal ViewRect FindBounds(PaintRect area)
    {
        return FindBounds(area.ToPhysicalRect());
    }
}
