using System;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Html;

// The keyboard, and the shortcuts for the selection
public abstract partial class HtmlController
{
    // Runs the shortcuts of the operating system and all other keys with a meaning. The result is
    // true if the controller uses the key.
    internal bool PressKey(KeyInput keyInput)
    {
        if (_loadedDocument is null)
        {
            return false;
        }

        ShowChanges();
        return ProcessKey(keyInput);
    }

    // The user has released a key. The result is true if the controller uses it.
    internal virtual bool ReleaseKey(KeyInput keyInput)
    {
        return false;
    }

    // The user has typed a text. The result is true if the controller uses it.
    internal virtual bool EnterText(string? typedText)
    {
        return false;
    }

    // The control has the keyboard focus, so the selection appears in the color of an active
    // control.
    internal virtual void ReceiveFocus(FocusReason reason)
    {
        UpdateMarks();
    }

    // The control has lost the keyboard focus, so the selection becomes gray.
    internal virtual void LoseFocus(FocusDestination destination)
    {
        UpdateMarks();
    }

    // Whether the Backspace and the Delete key relate to the rest of the line. On macOS, this is
    // the command key alone.
    private protected static bool DeletesLine(KeyboardShortcuts shortcuts, InputModifiers modifiers)
    {
        return OperatingSystem.IsMacOS()
            ? modifiers == shortcuts.CommandModifiers
            : modifiers == (shortcuts.CommandModifiers | InputModifiers.Shift);
    }

    /// <summary>
    /// Runs the command for a key. A derived class can process its own keys first, and call this
    /// method for all others. The typed text arrives separately.
    /// </summary>
    /// <param name="keyInput">The key that the user has pressed.</param>
    /// <returns>
    /// True if the key had an effect. Otherwise, the controls around this one can use it.
    /// </returns>
    protected virtual bool ProcessKey(KeyInput keyInput)
    {
        var shortcuts = Host.Shortcuts;
        if (shortcuts.Matches(ShortcutKind.Copy, keyInput))
        {
            // An empty selection leaves the shortcut to other controls.
            if (!HasSelection)
            {
                return false;
            }

            _ = Copy();
            return true;
        }

        if (shortcuts.Matches(ShortcutKind.SelectAll, keyInput))
        {
            SelectAll();
            return true;
        }

        return false;
    }
}
