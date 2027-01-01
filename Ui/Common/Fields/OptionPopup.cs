using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Dom.Elements;
using HyperText.Editing.Fields;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Fields;

// The options of a list, or the suggestions for a text field. The field keeps the focus, so the
// controller passes the keys on to this popup.
internal sealed class OptionPopup : FieldPopup
{
    // How far the keys "Page up" and "Page down" move
    private const int PageSize = 10;

    public ImmutableArray<ListChoice> Choices { get; }

    // Whether the user can choose several options, so that the popup stays open.
    public bool IsMultiple { get; }

    public double FontSize { get; }

    // The place of the current option in the list, or -1
    public int CurrentIndex { get; private set; }

    // The option that the keys have moved to, or null
    public OptionElement? Current => CurrentIndex >= 0
        ? Choices[CurrentIndex].Option
        : null;

    public event EventHandler? CurrentChanged;

    // Other options are on now, in a list with several choices.
    public event EventHandler? MarksChanged;

    // The user has clicked an option.
    public event Action<OptionElement>? Chosen;

    public OptionPopup(ImmutableArray<ListChoice> choices, OptionElement? current, bool isMultiple, double fontSize)
    {
        Choices = choices;
        IsMultiple = isMultiple;
        FontSize = fontSize;
        CurrentIndex = FindIndex(current);
    }

    // Goes to another option. The result is false if the key does not have a meaning here.
    public bool Move(InputKey key)
    {
        var count = Choices.Length;
        switch (key)
        {
            case InputKey.Down:
                return MoveTo(CurrentIndex + 1, 1);
            case InputKey.Up when CurrentIndex < 0:
                return MoveTo(count - 1, -1);
            case InputKey.Up:
                return MoveTo(CurrentIndex - 1, -1);
            case InputKey.PageDown:
                return MoveTo(int.Min(CurrentIndex + PageSize, count - 1), -1);
            case InputKey.PageUp:
                return MoveTo(int.Max(CurrentIndex - PageSize, 0), 1);
            case InputKey.Home:
                return MoveTo(0, 1);
            case InputKey.End:
                return MoveTo(count - 1, -1);
            default:
                return false;
        }
    }

    // Goes to the next option that starts with the letters that the user types.
    public void Search(string text, TypeAhead typeAhead)
    {
        var indexes = new List<int>();
        for (var i = 0; i < Choices.Length; i++)
        {
            if (Choices[i].IsEnabled)
            {
                indexes.Add(i);
            }
        }

        var texts = indexes.ConvertAll(index => Choices[index].Text);
        if (typeAhead.Find(text, texts, indexes.IndexOf(CurrentIndex)) is { } found)
        {
            ChangeCurrent(indexes[found]);
        }
    }

    // The toolkit has moved to another option itself, for example because of the mouse.
    public void SelectIndex(int index)
    {
        CurrentIndex = index;
    }

    // The user has clicked an option.
    public void Choose(int index)
    {
        if (Choices[index] is { IsEnabled: true, Option: { } option })
        {
            Chosen?.Invoke(option);
        }
    }

    public void UpdateMarks()
    {
        MarksChanged?.Invoke(this, EventArgs.Empty);
    }

    private int FindIndex(OptionElement? option)
    {
        for (var i = 0; i < Choices.Length; i++)
        {
            if (option is not null && Choices[i].Option == option)
            {
                return i;
            }
        }

        return -1;
    }

    // The step leads away from titles, lines and disabled options.
    private bool MoveTo(int index, int step)
    {
        while (index >= 0 && index < Choices.Length && !Choices[index].IsEnabled)
        {
            index += step;
        }

        if (index >= 0 && index < Choices.Length)
        {
            ChangeCurrent(index);
        }

        return true;
    }

    private void ChangeCurrent(int index)
    {
        CurrentIndex = index;
        CurrentChanged?.Invoke(this, EventArgs.Empty);
    }
}
