using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;

namespace HyperText.Ui.Common.Fields;

// How a user works with the different types of form fields.
internal static class FieldUse
{
    public static bool IsField(Element element)
    {
        return element is InputElement { FieldKind: not FieldKind.Hidden } or ButtonElement or SelectElement or TextAreaElement;
    }

    // Whether a click or the Space key does something at once. All other fields have parts of their
    // own for the mouse and the keyboard.
    public static bool ReactsToClick(HtmlElement field)
    {
        return ReactsToEnter(field) || field is InputElement { FieldKind: FieldKind.CheckBox or FieldKind.RadioButton };
    }

    // Whether the Enter key works like a click. In all other fields, it submits the form.
    public static bool ReactsToEnter(HtmlElement field)
    {
        return field is ButtonElement or InputElement
        {
            FieldKind: FieldKind.Submit
                or FieldKind.Image
                or FieldKind.Reset
                or FieldKind.Button
                or FieldKind.File
                or FieldKind.Color,
        };
    }

    // Whether the field displays the ring even if the user has clicked it, because the next keys go
    // into it.
    public static bool ShowsFocusAfterClick(HtmlElement field)
    {
        return field is TextAreaElement || (field is InputElement && !ReactsToClick(field) && field is not InputElement { FieldKind: FieldKind.Range });
    }

    // The Tab key only goes to one button of a group. The arrow keys go to the others.
    public static bool IsRepresentedByOther(Element element)
    {
        if (element is not InputElement { FieldKind: FieldKind.RadioButton } button)
        {
            return false;
        }

        if (RadioGroups.FindChecked(button) is { } current)
        {
            return current != button;
        }

        return element.Document.FocusTarget is InputElement focused && focused != button && RadioGroups.AreInSameGroup(button, focused);
    }
}
