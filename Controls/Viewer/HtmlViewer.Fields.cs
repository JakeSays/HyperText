using System;
using Avalonia;
using Avalonia.Input;
using HyperText.Controls.Fields;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Focus;
using HyperText.Dom.Forms;
using HyperText.Painting.Pages;
using HyperText.Style;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Controls.Viewer;

// The use of form fields
public sealed partial class HtmlViewer
{
    /// <summary>Defines the property <see cref="InputEnabled" />.</summary>
    public static readonly StyledProperty<bool> InputEnabledProperty =
        AvaloniaProperty.Register<HtmlViewer, bool>(nameof(InputEnabled));

    private readonly ProblemMessage _problemMessage = new();

    // The field that the user presses with the mouse, or null
    private HtmlElement? _pressedField;

    // The field that the user presses with the Space key, or null
    private HtmlElement? _spaceField;

    // What the last submission of a form has found, until the user gets to see it
    private FieldProblem? _problem;

    /// <summary>
    /// Whether the user can fill out the forms of a message. The default is false: the control
    /// displays the fields, but they do not react.
    /// </summary>
    /// <remarks>
    /// The control never sends anything itself. The event <see cref="FormSubmitted" /> reports the
    /// data to the host. Forms in messages are a common way to steal passwords, so a host should
    /// display where the data would go. The host can also read the current values of all fields
    /// from the <see cref="Html.HtmlControl.Document" />.
    /// </remarks>
    public bool InputEnabled
    {
        get => GetValue(InputEnabledProperty);
        set => SetValue(InputEnabledProperty, value);
    }

    private protected override bool FieldsEnabled => InputEnabled;

    // The field that has the focus, or null if the user cannot work with it
    private HtmlElement? CurrentField => InputEnabled && CurrentElement is HtmlElement { IsActuallyDisabled: false } element && FieldUse.IsField(element)
        ? element
        : null;

    /// <summary>
    /// The user has submitted a form, and all of its values are valid. This only happens if
    /// <see cref="InputEnabled" /> is true. The host decides whether the data goes anywhere.
    /// </summary>
    public event EventHandler<FormSubmittedEventArgs>? FormSubmitted;

    internal override bool CanUseField(Element element)
    {
        return InputEnabled && element is HtmlElement { IsActuallyDisabled: false } field && FieldUse.IsField(field);
    }

    internal void ReportSubmission(FormSubmission submission)
    {
        FormSubmitted?.Invoke(this, new FormSubmittedEventArgs(submission));
    }

    // The document is still working on the form, so the message has to wait until it has finished.
    internal void ReportProblem(FieldProblem problem)
    {
        _problem = problem;
    }

    /// <summary>Applies the setting for form fields.</summary>
    /// <param name="change">The property and its values.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == InputEnabledProperty)
        {
            LeaveElement();
            ConnectDocument();
            InvalidateMeasure();
            InvalidateVisual();
            Peer?.ScheduleUpdate();
        }
    }

    /// <summary>Activates the field that the user has pressed with the Space key.</summary>
    /// <param name="e">The key.</param>
    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        ShowChanges();
        if (e.Key is not Key.Space || _spaceField is not { } field)
        {
            return;
        }

        _spaceField = null;
        ChangeActiveElement(null);
        e.Handled = true;
        if (field == CurrentField)
        {
            ClickElement(field, 0, 0);
        }
    }

    private protected override bool PressField(PageHit hit, PointerPressedEventArgs e)
    {
        if (PressResizer(hit, e))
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
                PressList(select, hit, e);
                break;
            case InputElement { FieldKind: FieldKind.Range } slider:
                PressSlider(slider, e);
                break;
            case InputElement date when date == _dateEditor?.Field:
                PressDate(date, hit);
                break;
            default:
                if (!PressFieldButton(field, hit))
                {
                    PressText(e);
                }

                break;
        }

        return true;
    }

    private protected override bool ContinueFieldPress(PointerEventArgs e)
    {
        if (_resizedElement is { } element)
        {
            DragResizer(element, e);
            return true;
        }

        if (_pressedField is null)
        {
            return false;
        }

        if (_pressedField is InputElement { FieldKind: FieldKind.Range } slider)
        {
            DragSlider(slider, e);
        }
        else if (!ContinueListDrag(e) && !ContinueFieldDrag(e))
        {
            ContinueTextDrag(e);
        }

        return true;
    }

    private protected override bool ReleaseField(PointerReleasedEventArgs e)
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

        var hit = e.InitialPressMouseButton is MouseButton.Left
            ? FindHit(e.GetPosition(this))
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
        if (Peer is { } peer && FindStopBounds(target) is { } bounds)
        {
            peer.MoveFocus(target, bounds);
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
            _problemMessage.Show(this, bounds, problem.Message);
        }
    }

    // The result is true if the current field uses the key.
    private bool ProcessFieldKey(KeyEventArgs e)
    {
        if (CurrentField is not { } field || e.KeyModifiers is not KeyModifiers.None)
        {
            return false;
        }

        if (field is InputElement { FieldKind: FieldKind.Range } slider && ProcessSliderKey(slider, e.Key))
        {
            return true;
        }

        switch (e.Key)
        {
            case Key.Space when FieldUse.ReactsToClick(field):
                // The click only happens when the user releases the key. While the key is down,
                // most systems repeat it.
                _spaceField = field;
                ChangeActiveElement(field);
                return true;
            case Key.Enter when FieldUse.ReactsToEnter(field):
                ClickElement(field, 0, 0);
                return true;
            case Key.Enter:
                SubmitByEnter(field);
                return true;
            case Key.Up or Key.Left or Key.Down or Key.Right when field is InputElement { FieldKind: FieldKind.RadioButton } button:
                return ChooseNeighbor(button, e.Key is Key.Down or Key.Right);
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
