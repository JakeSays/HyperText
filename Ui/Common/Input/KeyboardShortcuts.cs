using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace HyperText.Ui.Common.Input;

/// <summary>
/// The shortcuts that all programs of an operating system share. A toolkit with its own list passes
/// that on, and all others use the defaults.
/// </summary>
public sealed class KeyboardShortcuts
{
    private readonly Dictionary<ShortcutKind, ImmutableArray<KeyShortcut>> _shortcuts;

    /// <summary>The key for commands, such as Control for Control+C.</summary>
    public InputModifiers CommandModifiers { get; }

    /// <summary>The key that extends the selection.</summary>
    public InputModifiers SelectionModifiers { get; }

    /// <summary>The key with which the arrow keys move by a whole word.</summary>
    public InputModifiers WordModifiers { get; }

    internal KeyboardShortcuts(
        InputModifiers commandModifiers,
        InputModifiers selectionModifiers,
        InputModifiers wordModifiers,
        Dictionary<ShortcutKind, ImmutableArray<KeyShortcut>> shortcuts)
    {
        CommandModifiers = commandModifiers;
        SelectionModifiers = selectionModifiers;
        WordModifiers = wordModifiers;
        _shortcuts = shortcuts;
    }

    /// <summary>Creates the defaults of the current operating system.</summary>
    /// <returns>The shortcuts.</returns>
    public static KeyboardShortcuts CreateDefaults()
    {
        return CreateDefaults(OperatingSystem.IsMacOS());
    }

    // The defaults of macOS, or those of Windows and Linux
    internal static KeyboardShortcuts CreateDefaults(bool isApple)
    {
        const InputModifiers Selection = InputModifiers.Shift;
        var command = isApple
            ? InputModifiers.Meta
            : InputModifiers.Control;
        var word = isApple
            ? InputModifiers.Alt
            : InputModifiers.Control;
        var shortcuts = new Dictionary<ShortcutKind, ImmutableArray<KeyShortcut>>
        {
            [ShortcutKind.Copy] = [new(InputKey.C, command), new(InputKey.Insert, InputModifiers.Control)],
            [ShortcutKind.Cut] = [new(InputKey.X, command)],
            [ShortcutKind.Paste] = [new(InputKey.V, command), new(InputKey.Insert, InputModifiers.Shift)],
            [ShortcutKind.Undo] = [new(InputKey.Z, command)],
            [ShortcutKind.Redo] = [new(InputKey.Y, command), new(InputKey.Z, command | Selection)],
            [ShortcutKind.SelectAll] = [new(InputKey.A, command)],
            [ShortcutKind.LineStart] = [new(InputKey.Home)],
            [ShortcutKind.LineEnd] = [new(InputKey.End)],
            [ShortcutKind.DocumentStart] = [new(InputKey.Home, command)],
            [ShortcutKind.DocumentEnd] = [new(InputKey.End, command)],
            [ShortcutKind.LineStartWithSelection] = [new(InputKey.Home, Selection)],
            [ShortcutKind.LineEndWithSelection] = [new(InputKey.End, Selection)],
            [ShortcutKind.DocumentStartWithSelection] = [new(InputKey.Home, command | Selection)],
            [ShortcutKind.DocumentEndWithSelection] = [new(InputKey.End, command | Selection)],
        };
        if (isApple)
        {
            // The keyboards of notebooks lack the keys Home and End.
            AddArrow(ShortcutKind.LineStart, InputKey.Left, command);
            AddArrow(ShortcutKind.LineEnd, InputKey.Right, command);
            AddArrow(ShortcutKind.LineStartWithSelection, InputKey.Left, command | Selection);
            AddArrow(ShortcutKind.LineEndWithSelection, InputKey.Right, command | Selection);
        }

        return new KeyboardShortcuts(command, Selection, word, shortcuts);

        void AddArrow(ShortcutKind kind, InputKey key, InputModifiers modifiers)
        {
            shortcuts[kind] = shortcuts[kind].Add(new KeyShortcut(key, modifiers));
        }
    }

    /// <summary>Checks whether the user has pressed one of the shortcuts of a kind.</summary>
    /// <param name="kind">The purpose of the shortcut.</param>
    /// <param name="input">The pressed key.</param>
    /// <returns>True if one of the shortcuts has the same keys.</returns>
    public bool Matches(ShortcutKind kind, KeyInput input)
    {
        foreach (var shortcut in _shortcuts[kind])
        {
            if (shortcut.Matches(input))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the shortcut that a menu displays.</summary>
    /// <param name="kind">The purpose of the shortcut.</param>
    /// <returns>
    /// The first shortcut, or null if the application has removed all of this kind.
    /// </returns>
    public KeyShortcut? FindFirst(ShortcutKind kind)
    {
        return _shortcuts[kind] is [var shortcut, ..]
            ? shortcut
            : null;
    }
}
