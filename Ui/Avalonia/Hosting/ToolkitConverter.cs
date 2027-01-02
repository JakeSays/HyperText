using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Input;
using HyperText.Ui.Common.Transfer;
using AvaloniaColor = Avalonia.Media.Color;
using Color = System.Drawing.Color;

namespace HyperText.Ui.Avalonia.Hosting;

// Converts between the types of Avalonia and those of the controllers.
internal static class ToolkitConverter
{
    public static ViewPoint Convert(Point point)
    {
        return new ViewPoint(point.X, point.Y);
    }

    public static Point Convert(ViewPoint point)
    {
        return new Point(point.X, point.Y);
    }

    public static ViewVector Convert(Vector distance)
    {
        return new ViewVector(distance.X, distance.Y);
    }

    public static Vector Convert(ViewVector distance)
    {
        return new Vector(distance.X, distance.Y);
    }

    public static ViewSize Convert(Size size)
    {
        return new ViewSize(size.Width, size.Height);
    }

    public static Size Convert(ViewSize size)
    {
        return new Size(size.Width, size.Height);
    }

    public static Rect Convert(ViewRect area)
    {
        return new Rect(area.Left, area.Top, area.Width, area.Height);
    }

    public static Color Convert(AvaloniaColor color)
    {
        return Color.FromArgb(color.A, color.R, color.G, color.B);
    }

    public static AvaloniaColor Convert(Color color)
    {
        return AvaloniaColor.FromArgb(color.A, color.R, color.G, color.B);
    }

    public static PointerInput Convert(PointerEventArgs e, Control control)
    {
        var window = TopLevel.GetTopLevel(control);
        var properties = e.GetCurrentPoint(control).Properties;
        var pressedButtons = PointerButtons.None;
        if (properties.IsLeftButtonPressed)
        {
            pressedButtons |= PointerButtons.Left;
        }

        if (properties.IsMiddleButtonPressed)
        {
            pressedButtons |= PointerButtons.Middle;
        }

        if (properties.IsRightButtonPressed)
        {
            pressedButtons |= PointerButtons.Right;
        }

        var releasedButton = (e as PointerReleasedEventArgs)?.InitialPressMouseButton switch
        {
            MouseButton.Left => PointerButtons.Left,
            MouseButton.Middle => PointerButtons.Middle,
            MouseButton.Right => PointerButtons.Right,
            _ => PointerButtons.None,
        };
        return new PointerInput(
            Convert(e.GetPosition(control)),
            Convert(e.GetPosition(window)),
            pressedButtons,
            releasedButton,
            KeyConverter.Convert(e.KeyModifiers),
            (e as PointerPressedEventArgs)?.ClickCount ?? 0,
            e.Pointer.Type is PointerType.Mouse);
    }

    public static TransferEffects Convert(DragDropEffects effects)
    {
        var result = TransferEffects.None;
        if (effects.HasFlag(DragDropEffects.Copy))
        {
            result |= TransferEffects.Copy;
        }

        if (effects.HasFlag(DragDropEffects.Move))
        {
            result |= TransferEffects.Move;
        }

        if (effects.HasFlag(DragDropEffects.Link))
        {
            result |= TransferEffects.Link;
        }

        return result;
    }

    public static DragDropEffects Convert(TransferEffects effects)
    {
        var result = DragDropEffects.None;
        if (effects.HasFlag(TransferEffects.Copy))
        {
            result |= DragDropEffects.Copy;
        }

        if (effects.HasFlag(TransferEffects.Move))
        {
            result |= DragDropEffects.Move;
        }

        if (effects.HasFlag(TransferEffects.Link))
        {
            result |= DragDropEffects.Link;
        }

        return result;
    }
}
