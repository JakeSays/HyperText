using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using HyperText.Ui.Common.Fields;

namespace HyperText.Ui.Avalonia.Fields;

// Displays the options of a list, or the suggestions for a text field. The control keeps the focus.
internal sealed class OptionView
{
    private readonly OptionPopup _popup;
    private readonly ListBox _list;

    // The list is at least as wide as the field.
    public OptionView(OptionPopup popup, double minimumWidth)
    {
        const double MaximumHeight = 400;
        _popup = popup;
        _list = new ListBox
        {
            Focusable = false,
            MinWidth = minimumWidth,
            MaxHeight = MaximumHeight,
            FontSize = popup.FontSize,
            ItemsSource = popup.Choices.Select(CreateItem).ToList(),
            SelectedIndex = popup.CurrentIndex,
        };

        // A list with a scroll bar at the bottom would hide its last option.
        ScrollViewer.SetHorizontalScrollBarVisibility(_list, ScrollBarVisibility.Disabled);
        _list.Tapped += (_, e) => ChooseTapped(e.Source as Visual);
        _list.SelectionChanged += (_, _) => popup.SelectIndex(_list.SelectedIndex);
        popup.CurrentChanged += (_, _) => ShowCurrent();
        popup.MarksChanged += (_, _) => UpdateMarks();
    }

    public void Open(Control control, Rect area)
    {
        PopupWindow.Open(_popup, control, area, _list, true);
        ShowCurrent();
    }

    private void ShowCurrent()
    {
        var index = _popup.CurrentIndex;
        _list.SelectedIndex = index;
        if (index >= 0)
        {
            _list.ScrollIntoView(index);
        }
    }

    // Displays which options are on in a list with several choices.
    private void UpdateMarks()
    {
        for (var i = 0; i < _popup.Choices.Length; i++)
        {
            if (_list.ContainerFromIndex(i) is ListBoxItem { Content: Panel panel } && panel.Children[0] is TextBlock mark)
            {
                mark.Opacity = _popup.Choices[i].Option is { IsSelected: true }
                    ? 1
                    : 0;
            }
        }
    }

    private void ChooseTapped(Visual? visual)
    {
        if (visual?.FindAncestorOfType<ListBoxItem>(true) is { } item && _list.IndexFromContainer(item) is >= 0 and var index)
        {
            _popup.Choose(index);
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

        if (_popup.IsMultiple)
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
