using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using HyperText.Dom.Elements;
using HyperText.Editing.Fields;

namespace HyperText.Controls.Fields;

// The options of a list or the suggestions for a text field. The field keeps the focus, so the
// control passes the keys on to this popup.
internal sealed class ListPopup
{
    // What a key moves by if the user presses "Page up" or "Page down"
    private const int PageSize = 10;

    private readonly FieldPopup _popup;
    private readonly ImmutableArray<ListChoice> _choices;
    private readonly ListBox _list;

    // Whether the user can choose several options, so that the popup stays open.
    private readonly bool _isMultiple;

    // The option that the keys have moved to, or null
    public OptionElement? Current => _list.SelectedIndex >= 0
        ? _choices[_list.SelectedIndex].Option
        : null;

    // The user has clicked an option.
    public event Action<OptionElement>? Chosen;

    public event EventHandler? Closed
    {
        add => _popup.Closed += value;
        remove => _popup.Closed -= value;
    }

    public ListPopup(Control control, Rect area, double fontSize, ImmutableArray<ListChoice> choices, OptionElement? current, bool isMultiple)
    {
        const double MaximumHeight = 400;
        _choices = choices;
        _isMultiple = isMultiple;
        _list = new ListBox
        {
            Focusable = false,
            MinWidth = area.Width,
            MaxHeight = MaximumHeight,
            FontSize = fontSize,
            ItemsSource = choices.Select(CreateItem).ToList(),
            SelectedIndex = FindIndex(current),
        };

        // A list with a scroll bar at the bottom would hide its last option.
        ScrollViewer.SetHorizontalScrollBarVisibility(_list, ScrollBarVisibility.Disabled);
        _list.Tapped += (_, e) => ChooseTapped(e.Source as Visual);
        _popup = new FieldPopup(control, area, _list, true);
    }

    public void Open()
    {
        _popup.Open();
        ShowCurrent();
    }

    public void Close()
    {
        _popup.Close();
    }

    public void Move(Rect area)
    {
        _popup.Move(area);
    }

    // Goes to another option. The result is false if the key does not have a meaning here.
    public bool Move(Key key)
    {
        var count = _choices.Length;
        var current = _list.SelectedIndex;
        switch (key)
        {
            case Key.Down:
                return MoveTo(current + 1, 1);
            case Key.Up when current < 0:
                return MoveTo(count - 1, -1);
            case Key.Up:
                return MoveTo(current - 1, -1);
            case Key.PageDown:
                return MoveTo(int.Min(current + PageSize, count - 1), -1);
            case Key.PageUp:
                return MoveTo(int.Max(current - PageSize, 0), 1);
            case Key.Home:
                return MoveTo(0, 1);
            case Key.End:
                return MoveTo(count - 1, -1);
            default:
                return false;
        }
    }

    // Goes to the next option that starts with the letters that the user types.
    public void Search(string text, TypeAhead typeAhead)
    {
        var indexes = new List<int>();
        for (var i = 0; i < _choices.Length; i++)
        {
            if (_choices[i].IsEnabled)
            {
                indexes.Add(i);
            }
        }

        var texts = indexes.ConvertAll(index => _choices[index].Text);
        if (typeAhead.Find(text, texts, indexes.IndexOf(_list.SelectedIndex)) is { } found)
        {
            _list.SelectedIndex = indexes[found];
            ShowCurrent();
        }
    }

    // Displays which options are on in a list with several choices.
    public void UpdateMarks()
    {
        for (var i = 0; i < _choices.Length; i++)
        {
            if (_list.ContainerFromIndex(i) is ListBoxItem { Content: Panel panel } && panel.Children[0] is TextBlock mark)
            {
                mark.Opacity = _choices[i].Option is { IsSelected: true }
                    ? 1
                    : 0;
            }
        }
    }

    private int FindIndex(OptionElement? option)
    {
        for (var i = 0; i < _choices.Length; i++)
        {
            if (option is not null && _choices[i].Option == option)
            {
                return i;
            }
        }

        return -1;
    }

    // The step leads away from titles, lines and disabled options.
    private bool MoveTo(int index, int step)
    {
        while (index >= 0 && index < _choices.Length && !_choices[index].IsEnabled)
        {
            index += step;
        }

        if (index >= 0 && index < _choices.Length)
        {
            _list.SelectedIndex = index;
            ShowCurrent();
        }

        return true;
    }

    private void ShowCurrent()
    {
        if (_list.SelectedIndex >= 0)
        {
            _list.ScrollIntoView(_list.SelectedIndex);
        }
    }

    private void ChooseTapped(Visual? visual)
    {
        if (visual?.FindAncestorOfType<ListBoxItem>(true) is { } item
            && _list.IndexFromContainer(item) is >= 0 and var index
            && _choices[index] is { IsEnabled: true, Option: { } option })
        {
            Chosen?.Invoke(option);
        }
    }

    private Control CreateItem(ListChoice choice)
    {
        const double LineSpace = 4;
        const double Space = 4;
        const double SideSpace = 8;
        var item = new ListBoxItem { Focusable = false, IsEnabled = choice.IsEnabled };
        if (choice.IsLine)
        {
            item.Content = new Separator { Margin = default };
            item.Padding = new Thickness(SideSpace, LineSpace);
            item.MinHeight = 0;
            return item;
        }

        item.Padding = new Thickness(SideSpace, Space);
        item.MinHeight = 0;
        item.Content = CreateContent(choice);
        return item;
    }

    private Control CreateContent(ListChoice choice)
    {
        const double Indentation = 16;
        const double DetailOpacity = 0.6;
        const double DetailSpace = 16;
        const string CheckMark = "\u2713 ";
        var text = new TextBlock { Text = choice.Text };
        if (choice.Option is null)
        {
            // The title of a group
            text.FontWeight = FontWeight.Bold;
            return text;
        }

        if (choice.IsInGroup)
        {
            text.Margin = new Thickness(Indentation, 0, 0, 0);
        }

        if (_isMultiple)
        {
            var opacity = choice.Option.IsSelected
                ? 1
                : 0;
            var mark = new TextBlock { Text = CheckMark, Opacity = opacity };
            return new StackPanel { Orientation = Orientation.Horizontal, Children = { mark, text } };
        }

        if (choice.Detail.Length == 0)
        {
            return text;
        }

        var detail = new TextBlock { Text = choice.Detail, Opacity = DetailOpacity, Margin = new Thickness(DetailSpace, 0, 0, 0) };
        DockPanel.SetDock(detail, Dock.Right);
        return new DockPanel { Children = { detail, text } };
    }
}
