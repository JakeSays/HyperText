using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using HyperText.Ui.Common.Fields;

namespace HyperText.Ui.Avalonia.Fields;

// Displays a popup of the controller below a form field, or above it if the window lacks room
// there.
internal static class PopupWindow
{
    // The area is that of the field in the control. A click outside the popup closes it if this is
    // allowed.
    public static void Open(FieldPopup popup, Control control, Rect area, Control content, bool closesOnClick)
    {
        var window = new Popup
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
        ((ISetLogicalParent)window).SetParent(control);
        popup.Closing += (_, _) => window.Close();
        window.Closed += (_, _) =>
        {
            ((ISetLogicalParent)window).SetParent(null);
            popup.ReportClosed();
        };
        window.Open();
    }
}
