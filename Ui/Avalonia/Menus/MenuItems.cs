using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Media;
using HyperText.Ui.Avalonia.Hosting;
using HyperText.Ui.Common.Menus;

namespace HyperText.Ui.Avalonia.Menus;

// Creates the items of a context menu.
internal static class MenuItems
{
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
            item.InputGesture = ToolkitConverter.Convert(shortcut);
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
