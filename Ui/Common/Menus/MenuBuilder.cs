using System;
using System.Collections.Generic;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Menus;

/// <summary>Collects the entries of a context menu.</summary>
public sealed class MenuBuilder
{
    private readonly KeyboardShortcuts _shortcuts;

    // Whether the next entry belongs to another group. The menu neither starts nor ends with a
    // line.
    private bool _startsGroup;

    /// <summary>The entries so far, including the lines between the groups.</summary>
    public List<MenuEntry> Entries { get; }

    /// <summary>Creates an empty menu.</summary>
    /// <param name="shortcuts">The shortcuts that the menu displays.</param>
    public MenuBuilder(KeyboardShortcuts shortcuts)
        : this(shortcuts, [])
    {
    }

    private MenuBuilder(KeyboardShortcuts shortcuts, List<MenuEntry> entries)
    {
        _shortcuts = shortcuts;
        Entries = entries;
    }

    /// <summary>
    /// Separates the next entry from the previous ones with a line. A menu neither starts nor ends
    /// with a line.
    /// </summary>
    public void StartGroup()
    {
        _startsGroup = Entries.Count > 0;
    }

    /// <summary>Adds an entry.</summary>
    /// <param name="label">The text for the user.</param>
    /// <param name="action">Runs when the user chooses the entry.</param>
    /// <param name="isEnabled">Whether the user can choose the entry.</param>
    /// <param name="shortcut">The shortcut that the menu displays beside the text, or null.</param>
    public void Add(string label, Action action, bool isEnabled = true, ShortcutKind? shortcut = null)
    {
        var key = shortcut is { } kind
            ? _shortcuts.FindFirst(kind)
            : null;
        AddEntry(new MenuEntry(label, action, isEnabled, key));
    }

    /// <summary>
    /// Adds the correct form of a misspelled word, which the menu displays in bold.
    /// </summary>
    /// <param name="word">The correct word.</param>
    /// <param name="action">Runs when the user chooses the word.</param>
    public void AddSuggestion(string word, Action action)
    {
        AddEntry(new MenuEntry(word, action, isSuggestion: true));
    }

    /// <summary>Adds an entry with a menu of its own.</summary>
    /// <param name="label">The text for the user.</param>
    /// <returns>The inner menu, which is empty.</returns>
    public MenuBuilder AddMenu(string label)
    {
        var entry = new MenuEntry(label, null);
        AddEntry(entry);
        return new MenuBuilder(_shortcuts, entry.Children);
    }

    private void AddEntry(MenuEntry entry)
    {
        if (_startsGroup)
        {
            Entries.Add(MenuEntry.CreateLine());
            _startsGroup = false;
        }

        Entries.Add(entry);
    }
}
