using System;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Editing.Fields;
using HyperText.Layout.Forms;
using HyperText.Painting.Pages;
using HyperText.Style;
using HyperText.Ui.Common.Fields;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Viewer;

// Changing dates and times. One part of them, such as the month, is the current one, and the arrow
// keys and the Tab key go to the others.
internal sealed partial class ViewerController
{
    // The date field that has the focus, or null
    private DateEditor? _dateEditor;

    private DatePopup? _datePopup;

    private void FollowDateFocus()
    {
        var field = CurrentField as InputElement;
        if (field is not null && !FieldRules.IsDate(field.FieldKind))
        {
            field = null;
        }

        if (field == _dateEditor?.Field)
        {
            return;
        }

        var previousEditor = _dateEditor;
        _dateEditor = field is null
            ? null
            : new DateEditor(field, FieldLabels);
        previousEditor?.Complete();
        ShowDatePart();
    }

    private void UseDate(Action<DateEditor> action)
    {
        if (_dateEditor is { } editor)
        {
            UseField(() =>
            {
                action(editor);
                ShowDatePart();
            });
        }
    }

    // The current part gets its look from the style sheets.
    private void ShowDatePart()
    {
        LoadedDocument?.Styles.ChangeFocusedPart(_dateEditor?.Field, _dateEditor?.CurrentName);
    }

    private void PressDate(InputElement field, PageHit hit)
    {
        var name = FindPartName(hit);
        if (name is PartNames.PickerIndicator)
        {
            OpenDates(field);
        }
        else if (name is not null)
        {
            UseDate(editor => editor.MoveTo(name));
        }
    }

    // The result is true if the date uses the key. The digits and letters arrive later as text.
    private bool ProcessDateKey(DateEditor editor, KeyInput keyInput)
    {
        var isPlain = keyInput.Modifiers is InputModifiers.None;
        var opensPopup = keyInput.Key switch
        {
            InputKey.F4 or InputKey.Space => isPlain,
            InputKey.Down => keyInput.Modifiers is InputModifiers.Alt,
            _ => false,
        };
        if (opensPopup)
        {
            OpenDates(editor.Field);
            return true;
        }

        if (keyInput.Key is InputKey.Tab && (isPlain || keyInput.Modifiers is InputModifiers.Shift))
        {
            var direction = isPlain
                ? 1
                : -1;
            return MoveInDate(editor, direction);
        }

        if (!isPlain)
        {
            return false;
        }

        var forwardStep = FieldLabels.Culture.TextInfo.IsRightToLeft
            ? -1
            : 1;
        switch (keyInput.Key)
        {
            case InputKey.Right:
                MoveInDate(editor, forwardStep);
                return true;
            case InputKey.Left:
                MoveInDate(editor, -forwardStep);
                return true;
            case InputKey.Up:
                UseDate(static editor => editor.Step(1));
                return true;
            case InputKey.Down:
                UseDate(static editor => editor.Step(-1));
                return true;
            case InputKey.Back or InputKey.Delete:
                UseDate(static editor => editor.Clear());
                return true;
            default:
                return false;
        }
    }

    // The result is false at the end of the date.
    private bool MoveInDate(DateEditor editor, int distance)
    {
        var isMoved = false;
        UseDate(_ => isMoved = editor.Move(distance));
        return isMoved;
    }

    private void OpenDates(InputElement field)
    {
        CloseDates();
        if (field.IsReadOnly || FindStopBounds(new StyleTarget(field)) is not { } bounds)
        {
            return;
        }

        var popup = new DatePopup(field, FieldLabels);
        popup.ValueChanged += (_, _) => UseDate(editor => editor.Replace(popup.Value));
        popup.Closed += (_, _) =>
        {
            if (_datePopup == popup)
            {
                _datePopup = null;
                Host.Focus(false);
            }
        };
        _datePopup = popup;
        _popupField = field;
        Host.OpenDates(popup, bounds);
    }

    private void CloseDates()
    {
        var popup = _datePopup;
        _datePopup = null;
        popup?.Close();
    }
}
