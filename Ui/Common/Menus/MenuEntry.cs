using System;
using System.Collections.Generic;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Menus;

// An entry of a context menu, or a line between two groups
internal sealed class MenuEntry
{
    public string Label { get; }

    // Null for a line, and for an entry with a menu of its own
    public Action? Action { get; }

    public bool IsEnabled { get; }

    // Only a hint for the user, because the control processes the keys itself
    public KeyShortcut? Shortcut { get; }

    // Whether the entry is the correct form of a misspelled word, which menus display in bold
    public bool IsSuggestion { get; }

    // The entries of the inner menu, or empty
    public List<MenuEntry> Children { get; } = [];

    public bool IsLine => Label.Length == 0;

    public MenuEntry(string label, Action? action, bool isEnabled = true, KeyShortcut? shortcut = null, bool isSuggestion = false)
    {
        Label = label;
        Action = action;
        IsEnabled = isEnabled;
        Shortcut = shortcut;
        IsSuggestion = isSuggestion;
    }

    public static MenuEntry CreateLine()
    {
        return new MenuEntry("", null);
    }
}
