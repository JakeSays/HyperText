using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace HyperText.Controls.Menus;

// Fills a context menu.
internal sealed class MenuBuilder
{
    private readonly ItemCollection _items;

    // Whether the next entry belongs to another group. The menu neither starts nor ends with a
    // line.
    private bool _startsGroup;

    public MenuBuilder(ItemCollection items)
    {
        _items = items;
    }

    public void StartGroup()
    {
        _startsGroup = _items.Count > 0;
    }

    // Adds an entry. The gesture is only a hint, because the control processes the keys itself.
    public MenuItem Add(string label, Action action, bool isEnabled = true, List<KeyGesture>? gestures = null)
    {
        var item = new MenuItem { Header = label, IsEnabled = isEnabled };
        if (gestures is [var gesture, ..])
        {
            item.InputGesture = gesture;
        }

        item.Click += (_, _) => action();
        AddItem(item);
        return item;
    }

    public void AddSuggestion(string word, Action action)
    {
        Add(word, action).FontWeight = FontWeight.Bold;
    }

    // Adds an entry with a menu of its own.
    public MenuBuilder AddMenu(string label)
    {
        var item = new MenuItem { Header = label };
        AddItem(item);
        return new MenuBuilder(item.Items);
    }

    private void AddItem(MenuItem item)
    {
        if (_startsGroup)
        {
            _items.Add(new Separator());
            _startsGroup = false;
        }

        _items.Add(item);
    }
}
