using System;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Focus;
using HyperText.Dom.Forms;
using HyperText.Painting.Pages;
using HyperText.Style;
using HyperText.Ui.Common.Fields;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Viewer;

// The use of form fields
internal sealed partial class ViewerController
{
    private readonly ProblemMessage _problemMessage;

    // The field that the user presses with the mouse, or null
    private HtmlElement? _pressedField;

    // The field that the user presses with the Space key, or null
    private HtmlElement? _spaceField;

    // What the last submission of a form has found, until the user gets to see it
    private FieldProblem? _problem;

    public bool InputEnabled
    {
        get;
        set
        {
            if (field != value)
            {
                ChangeLook(ref field, value);
                LeaveElement();
                ConnectDocument();
                Host.ScreenReader?.ScheduleUpdate();
            }
        }
    }

    private protected override bool FieldsEnabled => InputEnabled;

    // The field that has the focus, or null if the user cannot work with it
    private HtmlElement? CurrentField => InputEnabled && CurrentElement is HtmlElement { IsActuallyDisabled: false } element && FieldUse.IsField(element)
        ? element
        : null;

    public event EventHandler<FormSubmittedEventArgs>? FormSubmitted;

    internal override bool CanUseField(Element element)
    {
        return InputEnabled && element is HtmlElement { IsActuallyDisabled: false } field && FieldUse.IsField(field);
    }

    public void ReportSubmission(FormSubmission submission)
    {
        FormSubmitted?.Invoke(this, new FormSubmittedEventArgs(submission));
    }

    // The document is still working on the form, so the message has to wait until it has finished.
    public void ReportProblem(FieldProblem problem)
    {
        _problem = problem;
    }

    // Activates the field that the user has pressed with the Space key.
    internal override bool ReleaseKey(KeyInput keyInput)
    {
        ShowChanges();
        if (keyInput.Key is not InputKey.Space || _spaceField is not { } field)
        {
            return false;
        }

        _spaceField = null;
        ChangeActiveElement(null);
        if (field == CurrentField)
        {
            ClickElement(field, 0, 0);
        }

        return true;
    }

    private protected override bool PressField(PageHit hit, PointerInput pointer)
    {
        if (PressResizer(hit, pointer))
        {
            return true;
        }

        if (FindField(hit) is not { } field)
        {
            return false;
        }

        if (field.IsActuallyDisabled)
        {
            LeaveElement();
            return true;
        }

        _pressedField = field;
        FocusField(field);
        switch (field)
        {
            case SelectElement select:
                PressList(select, hit, pointer);
                break;
            case InputElement { FieldKind: FieldKind.Range } slider:
                PressSlider(slider, pointer);
                break;
            case InputElement date when date == _dateEditor?.Field:
                PressDate(date, hit);
                break;
            default:
                if (!PressFieldButton(field, hit))
                {
                    PressText(pointer);
                }

                break;
        }

        return true;
    }

    private protected override bool ContinueFieldPress(PointerInput pointer)
    {
        if (_resizedElement is { } element)
        {
            DragResizer(element, pointer);
            return true;
        }

        if (_pressedField is null)
        {
            return false;
        }

        if (_pressedField is InputElement { FieldKind: FieldKind.Range } slider)
        {
            DragSlider(slider, pointer);
        }
        else if (!ContinueListDrag(pointer) && !ContinueFieldDrag(pointer))
        {
            ContinueTextDrag(pointer);
        }

        return true;
    }

    private protected override bool ReleaseField(PointerInput pointer)
    {
        if (_resizedElement is not null)
        {
            EndFieldPress();
            return true;
        }

        if (_pressedField is not { } field)
        {
            return false;
        }

        var hit = pointer.IsLeftReleased
            ? FindHit(pointer.Position)
            : null;
        ReleaseFieldButton(hit);
        CompleteFieldClick();
        EndFieldPress();
        switch (field)
        {
            case SelectElement select:
                ReleaseList(select);
                break;
            case InputElement { FieldKind: FieldKind.Range } slider:
                ReleaseSlider(slider);
                break;
            case var other when FieldUse.ReactsToClick(other) && hit is { } place && FindField(place) == other && CurrentPage is { } page:
                // A form submits the place in an image, in the pixels of the document.
                var left = place.Point.X - place.Box.Borders.Left.ToDouble();
                var top = place.Point.Y - place.Box.Borders.Top.ToDouble();
                ClickElement(other, left / page.Tree.PageScale, top / page.Tree.PageScale);
                break;
        }

        return true;
    }

    private protected override void EndFieldPress()
    {
        _pressedField = null;
        _resizedElement = null;
        EndFieldButton();
        EndTextDrag();
    }

    // The document lacks a host as long as nobody can submit a form.
    private void ConnectDocument()
    {
        Document?.Host = InputEnabled
            ? new FieldHost(this, Limits)
            : null;
    }

    // The closest field around a place, or null if the place belongs to a link or to something else
    private HtmlElement? FindField(PageHit hit)
    {
        if (!InputEnabled)
        {
            return null;
        }

        for (Node? node = hit.Element; node is not null; node = node.GetComposedParent())
        {
            if (node is HtmlElement field && FieldUse.IsField(field))
            {
                return field;
            }

            if (IsLink(node) || node is LabelElement or HtmlElement { IsDetailsSummary: true })
            {
                return null;
            }
        }

        return null;
    }

    // The user has clicked a field. Most fields only display a ring if the user goes to them with
    // the keyboard.
    private void FocusField(HtmlElement field)
    {
        if (field == CurrentElement)
        {
            return;
        }

        LeaveElement();
        ClearSelection();
        ChangeFocus(field, FieldUse.ShowsFocusAfterClick(field));
        ReportFocus();
        ReportFieldFocus(field);
    }

    private void ReportFieldFocus(HtmlElement field)
    {
        var target = new StyleTarget(field);
        if (Host.ScreenReader is { } reader && FindStopBounds(target) is { } bounds)
        {
            reader.MoveFocus(target, bounds);
        }
    }

    private void ClickElement(HtmlElement element, double left, double top)
    {
        UseField(() => element.ClickByUser(left, top));
    }

    // Everything that the user does with a field goes through this method, because the document can
    // change at other places at the same time.
    private void UseField(Action action)
    {
        if (Document is not { } document)
        {
            return;
        }

        var previousElement = CurrentElement;
        _problemMessage.Close();
        action();
        document.Microtasks.Run();
        if (Document != document)
        {
            // The host has reacted to a form with another message.
            return;
        }

        FollowFocus();
        UpdatePage();
        if (_problem is { } problem)
        {
            _problem = null;
            ShowProblem(problem);
        }
        else if (CurrentField is { } field && field != previousElement)
        {
            // The user has clicked a label.
            ReportFieldFocus(field);
        }
    }

    private void ShowProblem(FieldProblem problem)
    {
        var target = new StyleTarget(problem.Field);
        if (FocusRules.IsFocusable(problem.Field))
        {
            SelectStop(target);
        }

        if ((FindStopBounds(new StyleTarget(problem.Anchor)) ?? FindStopBounds(target)) is { } bounds)
        {
            _problemMessage.Show(bounds, problem.Message);
        }
    }

    // The result is true if the current field uses the key.
    private bool ProcessFieldKey(KeyInput keyInput)
    {
        if (CurrentField is not { } field || keyInput.Modifiers is not InputModifiers.None)
        {
            return false;
        }

        if (field is InputElement { FieldKind: FieldKind.Range } slider && ProcessSliderKey(slider, keyInput.Key))
        {
            return true;
        }

        switch (keyInput.Key)
        {
            case InputKey.Space when FieldUse.ReactsToClick(field):
                // The click only happens when the user releases the key. While the key is down,
                // most systems repeat it.
                _spaceField = field;
                ChangeActiveElement(field);
                return true;
            case InputKey.Enter when FieldUse.ReactsToEnter(field):
                ClickElement(field, 0, 0);
                return true;
            case InputKey.Enter:
                SubmitByEnter(field);
                return true;
            case InputKey.Up or InputKey.Left or InputKey.Down or InputKey.Right when field is InputElement { FieldKind: FieldKind.RadioButton } button:
                return ChooseNeighbor(button, keyInput.Key is InputKey.Down or InputKey.Right);
            default:
                return false;
        }
    }

    private void SubmitByEnter(HtmlElement field)
    {
        UseField(() =>
        {
            _fieldEditor?.Complete();
            _dateEditor?.Complete();
            field.FormOwner?.SubmitByEnter(field);
        });
    }

    // As in browsers, the direction of the text does not matter for the arrow keys.
    private bool ChooseNeighbor(InputElement button, bool isForward)
    {
        if (CreateNavigator() is not { } navigator)
        {
            return false;
        }

        foreach (var neighbor in RadioGroups.FindNeighbors(button, isForward))
        {
            var target = new StyleTarget(neighbor);
            if (FocusRules.IsFocusable(neighbor) && navigator.FindPlace(target) is not null)
            {
                SelectStop(target);
                ClickElement(neighbor, 0, 0);
                return true;
            }
        }

        return false;
    }
}
