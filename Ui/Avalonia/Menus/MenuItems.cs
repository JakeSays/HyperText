using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Media;
using HyperText.Ui.Avalonia.Hosting;
using HyperText.Ui.Common.Menus;

namespace HyperText.Ui.Avalonia.Menus;

/// <summary>Creates the items of a context menu.</summary>
public static class MenuItems
{
    /// <summary>Adds an item for each entry. Inner menus become items with children.</summary>
    /// <param name="items">The items of a menu.</param>
    /// <param name="entries">
    /// The entries, usually from <see cref="MenuBuilder.Entries" />.
    /// </param>
    public static void AddAll(ItemCollection items, List<MenuEntry> entries)
    {
        foreach (var entry in entries)
        {
            if (entry.IsLine)
            {
                items.Add(new Separator());
            }
            else
            {
                items.Add(Create(entry));
            }
        }
    }

    private static MenuItem Create(MenuEntry entry)
    {
        var item = new MenuItem { Header = entry.Label, IsEnabled = entry.IsEnabled };
        if (entry.Shortcut is { } shortcut)
        {
            // This is only a hint, because the control processes the keys itself.
            item.InputGesture = KeyConverter.Convert(shortcut);
        }

        if (entry.IsSuggestion)
        {
            item.FontWeight = FontWeight.Bold;
        }

        if (entry.Action is { } action)
        {
            item.Click += (_, _) => action();
        }

        AddAll(item.Items, entry.Children);
        return item;
    }
}
