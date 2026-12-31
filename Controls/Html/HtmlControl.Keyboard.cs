using System;
using System.Collections.Generic;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.VisualTree;

namespace HyperText.Controls.Html;

// The shortcuts for the selection
public abstract partial class HtmlControl
{
    /// <summary>
    /// Runs the shortcuts of the platform and all other keys that the control knows.
    /// </summary>
    /// <param name="e">The key.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && _loadedDocument is not null)
        {
            ShowChanges();
            e.Handled = ProcessKey(e);
        }
    }

    private protected static bool Matches(List<KeyGesture> gestures, KeyEventArgs e)
    {
        foreach (var gesture in gestures)
        {
            if (gesture.Matches(e))
            {
                return true;
            }
        }

        return false;
    }

    // Whether the Backspace and the Delete key relate to the rest of the line. On macOS, this is
    // the command key alone.
    private protected static bool DeletesLine(PlatformHotkeyConfiguration shortcuts, KeyModifiers modifiers)
    {
        return OperatingSystem.IsMacOS()
            ? modifiers == shortcuts.CommandModifiers
            : modifiers == (shortcuts.CommandModifiers | KeyModifiers.Shift);
    }

    // The result is true if the control uses the key.
    private protected virtual bool ProcessKey(KeyEventArgs e)
    {
        if (this.GetPlatformSettings()?.HotkeyConfiguration is not { } shortcuts)
        {
            return false;
        }

        if (Matches(shortcuts.Copy, e))
        {
            // An empty selection leaves the shortcut to other controls.
            if (!HasSelection)
            {
                return false;
            }

            _ = Copy();
            return true;
        }

        if (Matches(shortcuts.SelectAll, e))
        {
            SelectAll();
            return true;
        }

        return false;
    }
}
