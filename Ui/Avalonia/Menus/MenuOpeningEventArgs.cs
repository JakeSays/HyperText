using System.ComponentModel;
using Avalonia.Controls;
using HyperText.Dom;

namespace HyperText.Ui.Avalonia.Menus;

/// <summary>
/// Describes a context menu before the user sees it. The host can add, change and remove entries,
/// or cancel the event and display something of its own.
/// </summary>
public sealed class MenuOpeningEventArgs : CancelEventArgs
{
    /// <summary>The entries of the menu.</summary>
    public ItemCollection Items { get; }

    /// <summary>The element under the mouse or beside the caret, or null.</summary>
    public Element? Element { get; }

    /// <summary>The misspelled word under the mouse or beside the caret, or null.</summary>
    public string? MisspelledWord { get; }

    /// <summary>Creates a description, for a control with a context menu of its own.</summary>
    /// <param name="items">The entries of the menu.</param>
    /// <param name="element">The element under the mouse or beside the caret, or null.</param>
    /// <param name="misspelledWord">
    /// The misspelled word under the mouse or beside the caret, or null.
    /// </param>
    public MenuOpeningEventArgs(ItemCollection items, Element? element, string? misspelledWord)
    {
        Items = items;
        Element = element;
        MisspelledWord = misspelledWord;
    }
}
