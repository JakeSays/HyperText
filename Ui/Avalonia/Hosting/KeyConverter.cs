using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Avalonia.Input;
using Avalonia.Input.Platform;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Avalonia.Hosting;

/// <summary>
/// Converts between the keys and shortcuts of Avalonia and those of the editor, for a control that
/// processes keys itself.
/// </summary>
public static class KeyConverter
{
    /// <summary>Converts a key that the user has pressed or released.</summary>
    /// <param name="e">The event of the key.</param>
    /// <returns>The key for the editor.</returns>
    public static KeyInput Convert(KeyEventArgs e)
    {
        // Both enumerations have the same numbers, and our own only lacks the names of some keys.
        return new KeyInput((InputKey)e.Key, Convert(e.KeyModifiers));
    }

    /// <summary>Converts a shortcut of the editor.</summary>
    /// <param name="shortcut">The shortcut.</param>
    /// <returns>The shortcut of Avalonia, for example for a menu.</returns>
    public static KeyGesture Convert(KeyShortcut shortcut)
    {
        return new KeyGesture((Key)shortcut.Key, Convert(shortcut.Modifiers));
    }

    /// <summary>Converts the keys that the user holds down.</summary>
    /// <param name="modifiers">The keys in Avalonia.</param>
    /// <returns>The same keys for the editor.</returns>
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

    /// <summary>Converts the keys that the user holds down.</summary>
    /// <param name="modifiers">The keys of the editor.</param>
    /// <returns>The same keys for Avalonia.</returns>
    public static KeyModifiers Convert(InputModifiers modifiers)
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

    /// <summary>
    /// Converts the shortcuts of the operating system, which Avalonia has in the settings of the
    /// platform.
    /// </summary>
    /// <param name="configuration">The shortcuts of Avalonia.</param>
    /// <returns>The same shortcuts for the editor.</returns>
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
}
