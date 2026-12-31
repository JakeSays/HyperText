using System;
using HyperText.Dom.Elements;

namespace HyperText.Dom.Forms;

/// <summary>A live collection of the options in a list, which can also change them.</summary>
public sealed class OptionsCollection : ElementCollection
{
    private readonly SelectElement _select;

    /// <summary>
    /// The number of options. A larger number adds empty options at the end, and a smaller one
    /// removes the last options.
    /// </summary>
    public new int Count
    {
        get => base.Count;
        set => _select.Count = value;
    }

    /// <summary>
    /// The position of the first option that is chosen, or -1. A new value chooses this option
    /// alone.
    /// </summary>
    public int SelectedIndex
    {
        get => _select.SelectedIndex;
        set => _select.SelectedIndex = value;
    }

    /// <summary>Returns an option by its position, or replaces it.</summary>
    /// <param name="index">
    /// The position, starting at 0. Setting an option behind the end adds empty ones in front of
    /// it.
    /// </param>
    /// <returns>
    /// The option, or null if the position is outside of the collection. Setting null removes the
    /// option.
    /// </returns>
    public new OptionElement? this[int index]
    {
        get => (OptionElement?)base[index];
        set => _select[index] = value;
    }

    internal OptionsCollection(SelectElement select)
        : base(new OptionSequence(select, _ => true))
    {
        _select = select;
    }

    /// <summary>Adds an option or a group of options.</summary>
    /// <param name="item">The <c>option</c> or <c>optgroup</c> element.</param>
    /// <param name="before">The option or group after the new one, or null for the end.</param>
    /// <exception cref="ArgumentException">The item is another element.</exception>
    /// <exception cref="DomException">
    /// The item cannot be there, or the other one is not in the list.
    /// </exception>
    public void Add(HtmlElement item, HtmlElement? before = null)
    {
        _select.Add(item, before);
    }

    /// <summary>Adds an option or a group of options.</summary>
    /// <param name="item">The <c>option</c> or <c>optgroup</c> element.</param>
    /// <param name="index">
    /// The position of the option after the new item. If there is none, the item goes to the end.
    /// </param>
    /// <exception cref="ArgumentException">The item is another element.</exception>
    /// <exception cref="DomException">The item cannot be there.</exception>
    public void Add(HtmlElement item, int index)
    {
        _select.Add(item, index);
    }

    /// <summary>Removes an option. If there is none at the position, nothing happens.</summary>
    /// <param name="index">The position.</param>
    public void RemoveAt(int index)
    {
        _select.RemoveAt(index);
    }
}
