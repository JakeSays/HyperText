using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Ui.Common.Geometry;

namespace HyperText.Ui.Common.Menus;

// A context menu that the control has to display
internal sealed class MenuRequest
{
    // The place of its upper left corner in the control
    public ViewPoint Position { get; }

    public List<MenuEntry> Entries { get; }

    // The element under the mouse or beside the caret, or null
    public Element? Element { get; }

    // The misspelled word that the first entries belong to, or null
    public string? MisspelledWord { get; }

    public MenuRequest(ViewPoint position, List<MenuEntry> entries, Element? element, string? misspelledWord)
    {
        Position = position;
        Entries = entries;
        Element = element;
        MisspelledWord = misspelledWord;
    }
}
