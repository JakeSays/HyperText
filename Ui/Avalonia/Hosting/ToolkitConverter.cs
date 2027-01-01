using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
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

    // Both enumerations have the same numbers, and our own only lacks the names of some keys.
    public static KeyInput Convert(KeyEventArgs e)
    {
        return new KeyInput((InputKey)e.Key, Convert(e.KeyModifiers));
    }

    public static KeyGesture Convert(KeyShortcut shortcut)
    {
        return new KeyGesture((Key)shortcut.Key, Convert(shortcut.Modifiers));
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
            Convert(e.KeyModifiers),
            (e as PointerPressedEventArgs)?.ClickCount ?? 0,
            e.Pointer.Type is PointerType.Mouse);
    }

    public static InputModifiers Convert(KeyModifiers modifiers)
    {
        var result = InputModifiers.None;
        if (modifiers.HasFlag(KeyModifiers.Alt))
        {
            result |= InputModifiers.Alt;
        }

        if (modifiers.HasFlag(KeyModifiers.Control))
        {
            result |= InputModifiers.Control;
        }

        if (modifiers.HasFlag(KeyModifiers.Shift))
        {
            result |= InputModifiers.Shift;
        }

        if (modifiers.HasFlag(KeyModifiers.Meta))
        {
            result |= InputModifiers.Meta;
        }

        return result;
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

    public static KeyboardShortcuts Convert(PlatformHotkeyConfiguration configuration)
    {
        var shortcuts = new Dictionary<ShortcutKind, ImmutableArray<KeyShortcut>>
        {
            [ShortcutKind.Copy] = Convert(configuration.Copy),
            [ShortcutKind.Cut] = Convert(configuration.Cut),
            [ShortcutKind.Paste] = Convert(configuration.Paste),
            [ShortcutKind.Undo] = Convert(configuration.Undo),
            [ShortcutKind.Redo] = Convert(configuration.Redo),
            [ShortcutKind.SelectAll] = Convert(configuration.SelectAll),
            [ShortcutKind.LineStart] = Convert(configuration.MoveCursorToTheStartOfLine),
            [ShortcutKind.LineEnd] = Convert(configuration.MoveCursorToTheEndOfLine),
            [ShortcutKind.DocumentStart] = Convert(configuration.MoveCursorToTheStartOfDocument),
            [ShortcutKind.DocumentEnd] = Convert(configuration.MoveCursorToTheEndOfDocument),
            [ShortcutKind.LineStartWithSelection] = Convert(configuration.MoveCursorToTheStartOfLineWithSelection),
            [ShortcutKind.LineEndWithSelection] = Convert(configuration.MoveCursorToTheEndOfLineWithSelection),
            [ShortcutKind.DocumentStartWithSelection] = Convert(configuration.MoveCursorToTheStartOfDocumentWithSelection),
            [ShortcutKind.DocumentEndWithSelection] = Convert(configuration.MoveCursorToTheEndOfDocumentWithSelection),
        };
        return new KeyboardShortcuts(
            Convert(configuration.CommandModifiers),
            Convert(configuration.SelectionModifiers),
            Convert(configuration.WholeWordTextActionModifiers),
            shortcuts);
    }

    private static ImmutableArray<KeyShortcut> Convert(List<KeyGesture> gestures)
    {
        return [.. gestures.Select(static gesture => new KeyShortcut((InputKey)gesture.Key, Convert(gesture.KeyModifiers)))];
    }

    private static KeyModifiers Convert(InputModifiers modifiers)
    {
        var result = KeyModifiers.None;
        if (modifiers.HasFlag(InputModifiers.Alt))
        {
            result |= KeyModifiers.Alt;
        }

        if (modifiers.HasFlag(InputModifiers.Control))
        {
            result |= KeyModifiers.Control;
        }

        if (modifiers.HasFlag(InputModifiers.Shift))
        {
            result |= KeyModifiers.Shift;
        }

        if (modifiers.HasFlag(InputModifiers.Meta))
        {
            result |= KeyModifiers.Meta;
        }

        return result;
    }
}
