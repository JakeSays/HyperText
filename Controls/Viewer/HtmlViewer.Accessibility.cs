using System.Globalization;
using HyperText.Controls.Accessibility;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Editing.Fields;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Controls.Viewer;

// Working with form fields through a screen reader. The keyboard focus stays where it is.
public sealed partial class HtmlViewer
{
    internal override void ChangeFieldValue(Element field, string value)
    {
        if (!CanUseField(field))
        {
            return;
        }

        if (field is InputElement { FieldKind: FieldKind.Range } slider)
        {
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number))
            {
                UseField(() =>
                {
                    if (slider.MoveSliderToValue(number))
                    {
                        slider.ReportChangeByUser();
                    }
                });
            }
        }
        else if (field is InputElement date && FieldRules.IsDate(date.FieldKind))
        {
            // Only a complete date in the form of HTML is possible.
            if (value.Length == 0 || date.FindMoment(value) is not null)
            {
                UseField(() => new DateEditor(date, FieldLabels).Replace(value));
            }
        }
        else if (field is TextFieldElement text && FieldText.IsTextField(text))
        {
            UseField(() =>
            {
                var editor = FindEditor(text);
                if (editor.IsEditable && editor.ReplaceText(value))
                {
                    editor.Complete();
                }
            });
        }
    }

    internal override void ChooseOption(OptionElement option, OptionAction action)
    {
        if (option.IsActuallyDisabled || option.FindSelect() is not { } select || !CanUseField(select))
        {
            return;
        }

        var isOn = action is not OptionAction.Remove;
        if (select.IsMultiple && action is not OptionAction.Choose)
        {
            if (option.IsSelected != isOn)
            {
                ChangeOptions(FindSelector(select), selector => selector.Press(option, false, true), true);
            }
        }
        else if (isOn)
        {
            ChangeOptions(FindSelector(select), selector => selector.Choose(option), true);
        }
    }

    internal override bool IsListOpen(Element list)
    {
        return _listPopup is not null && CurrentField == list;
    }

    // The keys belong to the field with the focus, so the list needs it.
    internal override void ToggleList(Element list)
    {
        if (list is not SelectElement select || !CanUseField(select))
        {
            return;
        }

        if (IsListOpen(list))
        {
            CloseList();
        }
        else
        {
            FocusField(select);
            OpenList(select);
        }
    }
}
