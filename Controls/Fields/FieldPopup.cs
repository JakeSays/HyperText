using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;

namespace HyperText.Controls.Fields;

// Something that appears below a form field, or above it if the window lacks room there
internal sealed class FieldPopup
{
    private readonly Popup _popup;

    public bool IsOpen => _popup.IsOpen;

    // The user or the program has closed the popup.
    public event EventHandler? Closed;

    // The control displays the message, and the area is that of the field in it. A click outside of
    // the popup closes it if this is allowed.
    public FieldPopup(Control control, Rect area, Control content, bool closesOnClick)
    {
        _popup = new Popup
        {
            PlacementTarget = control,
            PlacementRect = area,
            Placement = PlacementMode.AnchorAndGravity,
            PlacementAnchor = PopupAnchor.BottomLeft,
            PlacementGravity = PopupGravity.BottomRight,
            IsLightDismissEnabled = closesOnClick,
            Child = new FlyoutPresenter { Content = content, Padding = default },
        };

        // The content only gets the theme of the application from a parent.
        ((ISetLogicalParent)_popup).SetParent(control);
        _popup.Closed += (_, _) =>
        {
            ((ISetLogicalParent)_popup).SetParent(null);
            Closed?.Invoke(this, EventArgs.Empty);
        };
    }

    public void Open()
    {
        _popup.Open();
    }

    public void Close()
    {
        _popup.Close();
    }

    // The field has moved, for example because the user has scrolled the message.
    public void Move(Rect area)
    {
        _popup.PlacementRect = area;
    }
}
