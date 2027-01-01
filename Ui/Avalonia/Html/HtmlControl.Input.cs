using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Input.GestureRecognizers;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using HyperText.Ui.Avalonia.Accessibility;
using HyperText.Ui.Avalonia.Hosting;
using HyperText.Ui.Avalonia.Menus;
using HyperText.Ui.Avalonia.Transfer;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Input;
using HyperText.Ui.Common.Menus;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Avalonia.Html;

// The mouse, the keyboard, dropping and the context menu
public abstract partial class HtmlControl
{
    // The movement of a finger only belongs to the control if the finger is on a box that can move.
    private readonly ScrollGestureRecognizer _touchRecognizer = new() { IsScrollInertiaEnabled = true };

    /// <summary>The words in the context menu.</summary>
    public MenuLabels MenuLabels => Controller.MenuLabels;

    /// <summary>
    /// The user opens the context menu. If the host sets <see cref="Control.ContextMenu" /> or
    /// <see cref="Control.ContextFlyout" />, that menu appears in place of the one of this control.
    /// </summary>
    public event EventHandler<MenuOpeningEventArgs>? MenuOpening;

    // Displays the entries, unless the application does something else in the event.
    internal void ShowMenu(MenuRequest request)
    {
        var menu = new MenuFlyout
        {
            Placement = PlacementMode.AnchorAndGravity,
            PlacementAnchor = PopupAnchor.TopLeft,
            PlacementGravity = PopupGravity.BottomRight,
            HorizontalOffset = request.Position.X,
            VerticalOffset = request.Position.Y,
        };
        MenuItems.AddAll(menu.Items, request.Entries);
        var document = Document;
        var arguments = new MenuOpeningEventArgs(menu.Items, request.Element, request.MisspelledWord);
        MenuOpening?.Invoke(this, arguments);
        if (!arguments.Cancel && menu.Items.Count > 0 && Document == document && TopLevel.GetTopLevel(this) is not null)
        {
            menu.ShowAt(this);
        }
    }

    /// <summary>
    /// Runs the shortcuts of the platform and all other keys that the control knows.
    /// </summary>
    /// <param name="e">The key.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled)
        {
            e.Handled = Controller.PressKey(ToolkitConverter.Convert(e));
        }
    }

    /// <summary>Ends the action of a key that the user has pressed.</summary>
    /// <param name="e">The key.</param>
    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (Controller.ReleaseKey(ToolkitConverter.Convert(e)))
        {
            e.Handled = true;
        }
    }

    /// <summary>Adds the text that the user types.</summary>
    /// <param name="e">The text.</param>
    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        if (!e.Handled)
        {
            e.Handled = Controller.EnterText(e.Text);
        }
    }

    /// <summary>Displays the selection in the color of an active control, and the caret.</summary>
    /// <param name="e">Information about the change.</param>
    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        Controller.ReceiveFocus(FindReason(e));
    }

    /// <summary>Displays the selection in gray, and hides the caret.</summary>
    /// <param name="e">Information about the change.</param>
    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        Controller.LoseFocus(FindDestination(e));
    }

    /// <summary>
    /// Displays the URI of the link under the mouse, or continues what the user has started with a
    /// button.
    /// </summary>
    /// <param name="e">The place of the mouse.</param>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (Controller.MovePointer(ToolkitConverter.Convert(e, this)))
        {
            e.Handled = true;
        }
    }

    /// <summary>Resets the link under the mouse.</summary>
    /// <param name="e">The place of the mouse.</param>
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        Controller.LeavePointer();
    }

    /// <summary>Remembers the link that the user presses, or starts a selection.</summary>
    /// <param name="e">The place of the mouse and the button.</param>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        _host.RememberPress(e);
        if (Controller.PressPointer(ToolkitConverter.Convert(e, this)))
        {
            e.Handled = true;
        }

        // The recognizer starts before the first movement, so it has to know whether there is
        // anything to scroll.
        _touchRecognizer.CanHorizontallyScroll = Controller.AllowsHorizontalTouch;
        _touchRecognizer.CanVerticallyScroll = Controller.AllowsVerticalTouch;
    }

    /// <summary>
    /// Activates the link that the user pressed, stops or plays an animated image, or ends a
    /// selection.
    /// </summary>
    /// <param name="e">The place of the mouse and the button.</param>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _host.ForgetPress();
        if (Controller.ReleasePointer(ToolkitConverter.Convert(e, this)))
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// Ends everything that the user has started with the mouse, because another control uses it
    /// now.
    /// </summary>
    /// <param name="e">Information about the mouse.</param>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        Controller.CancelPointer();
    }

    /// <summary>
    /// Scrolls the box under the mouse, unless the message around it has to move.
    /// </summary>
    /// <param name="e">The movement of the wheel.</param>
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (!e.Handled)
        {
            e.Handled = Controller.TurnWheel(ToolkitConverter.Convert(e, this), ToolkitConverter.Convert(e.Delta));
        }
    }

    private static void AcceptInput()
    {
        TextInputMethodClientRequestedEvent.AddClassHandler<HtmlControl>(static (control, e) =>
        {
            if (control.Controller.AcceptsText)
            {
                e.Client = control.InputClient;
            }
        });
        ContextRequestedEvent.AddClassHandler<HtmlControl>(static (control, e) => control.RequestMenu(e));
        DragDrop.AllowDropProperty.OverrideDefaultValue<HtmlControl>(true);
        DragDrop.DragEnterEvent.AddClassHandler<HtmlControl>(static (control, e) => control.DragOver(e));
        DragDrop.DragOverEvent.AddClassHandler<HtmlControl>(static (control, e) => control.DragOver(e));
        DragDrop.DragLeaveEvent.AddClassHandler<HtmlControl>(static (control, _) => control.Controller.EndDrop());
        DragDrop.DropEvent.AddClassHandler<HtmlControl>(static (control, e) => control.Drop(e));
    }

    private static FocusReason FindReason(FocusChangedEventArgs e)
    {
        // For screen readers, an inner control has the focus in place of an element.
        if (e.Source is PeerOwner)
        {
            return FocusReason.InnerElement;
        }

        if (e.NavigationMethod is not NavigationMethod.Tab)
        {
            return FocusReason.Other;
        }

        return e.KeyModifiers.HasFlag(KeyModifiers.Shift)
            ? FocusReason.TabBackward
            : FocusReason.TabForward;
    }

    private FocusDestination FindDestination(FocusChangedEventArgs e)
    {
        if (e.NewFocusedElement is null)
        {
            return FocusDestination.OtherApplication;
        }

        return e.NewFocusedElement is Visual element && (element == this || this.IsVisualAncestorOf(element))
            ? FocusDestination.InnerElement
            : FocusDestination.OtherControl;
    }

    private void StartTouch()
    {
        GestureRecognizers.Add(_touchRecognizer);
        ScrollGesture += (_, e) =>
        {
            if (!e.Handled && e.Source == this)
            {
                e.Handled = Controller.MoveTouch(e.Id, ToolkitConverter.Convert(e.Delta));
            }
        };
        ScrollGestureEnded += (_, e) => Controller.EndTouch(e.Id);
    }

    private void RequestMenu(ContextRequestedEventArgs e)
    {
        if (e.Handled || ContextMenu is not null || ContextFlyout is not null || Document is null)
        {
            return;
        }

        e.Handled = true;

        // The position is missing if the user has pressed the menu key.
        var point = e.TryGetPosition(this, out var position)
            ? ToolkitConverter.Convert(position)
            : default(ViewPoint?);
        _ = Controller.OpenMenu(point);
    }

    private void DragOver(DragEventArgs e)
    {
        ApplyEffect(e, Controller.DragOver(CreateInput(e)));
    }

    private void Drop(DragEventArgs e)
    {
        ApplyEffect(e, Controller.Drop(CreateInput(e)));
    }

    private DropInput CreateInput(DragEventArgs e)
    {
        return new DropInput(
            ToolkitConverter.Convert(e.GetPosition(this)),
            ToolkitConverter.Convert(e.KeyModifiers),
            ToolkitConverter.Convert(e.DragEffects),
            new DroppedContent(e.DataTransfer));
    }

    // If the control cannot use the content, something around it possibly can.
    private void ApplyEffect(DragEventArgs e, TransferEffects? effect)
    {
        if (effect is { } usedEffect)
        {
            e.Handled = true;
            e.DragEffects = ToolkitConverter.Convert(usedEffect);
        }
        else if (this.FindAncestorOfType<Interactive>() is not { } parent || !DragDrop.GetAllowDrop(parent))
        {
            e.Handled = true;
            e.DragEffects = DragDropEffects.None;
        }
    }
}
