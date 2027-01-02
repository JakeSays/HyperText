using System;
using System.Collections.Generic;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Menus;

/// <summary>An entry of a context menu, or a line between two groups.</summary>
public sealed class MenuEntry
{
    /// <summary>The text for the user, or an empty string for a line.</summary>
    public string Label { get; }

    /// <summary>
    /// Runs when the user chooses the entry. The value is null for a line, and for an entry with a
    /// menu of its own.
    /// </summary>
    public Action? Action { get; }

    /// <summary>Whether the user can choose the entry.</summary>
    public bool IsEnabled { get; }

    /// <summary>
    /// The shortcut beside the text, or null. It is only a hint for the user, because the control
    /// processes the keys itself.
    /// </summary>
    public KeyShortcut? Shortcut { get; }

    /// <summary>
    /// Whether the entry is the correct form of a misspelled word, which menus display in bold.
    /// </summary>
    public bool IsSuggestion { get; }

    /// <summary>The entries of the inner menu, or an empty list.</summary>
    public List<MenuEntry> Children { get; } = [];

    /// <summary>Whether this is a line between two groups.</summary>
    public bool IsLine => Label.Length == 0;

    internal MenuEntry(string label, Action? action, bool isEnabled = true, KeyShortcut? shortcut = null, bool isSuggestion = false)
    {
        Label = label;
        Action = action;
        IsEnabled = isEnabled;
        Shortcut = shortcut;
        IsSuggestion = isSuggestion;
    }

    internal static MenuEntry CreateLine()
    {
        return new MenuEntry("", null);
    }
}
