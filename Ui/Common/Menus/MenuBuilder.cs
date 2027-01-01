using System;
using System.Collections.Generic;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Menus;

// Collects the entries of a context menu.
internal sealed class MenuBuilder
{
    private readonly KeyboardShortcuts _shortcuts;

    // Whether the next entry belongs to another group. The menu neither starts nor ends with a
    // line.
    private bool _startsGroup;

    public List<MenuEntry> Entries { get; }

    public MenuBuilder(KeyboardShortcuts shortcuts)
        : this(shortcuts, [])
    {
    }

    private MenuBuilder(KeyboardShortcuts shortcuts, List<MenuEntry> entries)
    {
        _shortcuts = shortcuts;
        Entries = entries;
    }

    public void StartGroup()
    {
        _startsGroup = Entries.Count > 0;
    }

    public void Add(string label, Action action, bool isEnabled = true, ShortcutKind? shortcut = null)
    {
        var key = shortcut is { } kind
            ? _shortcuts.FindFirst(kind)
            : null;
        AddEntry(new MenuEntry(label, action, isEnabled, key));
    }

    public void AddSuggestion(string word, Action action)
    {
        AddEntry(new MenuEntry(word, action, isSuggestion: true));
    }

    // Adds an entry with a menu of its own.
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
