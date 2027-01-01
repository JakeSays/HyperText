using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using HyperText.Ui.Common.Fields;

namespace HyperText.Ui.Avalonia.Fields;

// Lets the user choose a time from lists with the hours, the minutes, and perhaps the seconds.
internal sealed class TimeLists
{
    private const double ListHeight = 220;

    private readonly StackPanel _panel = new() { Orientation = Orientation.Horizontal };
    private readonly NumberList _hours;
    private readonly NumberList _minutes;

    // Null if the field does not display the seconds
    private readonly NumberList? _seconds;

    public Control Content => _panel;

    // Null until the user has chosen the first number. All others start with their first number
    // then.
    public TimeSpan? Time => _hours.Number is null && _minutes.Number is null && _seconds?.Number is null
        ? null
        : new TimeSpan(_hours.Number ?? _hours.First, _minutes.Number ?? _minutes.First, _seconds?.Number ?? _seconds?.First ?? 0);

    public event Action<TimeSpan>? TimeChanged;

    public TimeLists(DatePopup popup)
    {
        var time = popup.InitialTime;
        _hours = AddList(TimeNumbers.CreateHours(popup.Field, popup.Labels), time?.Hours);
        _minutes = AddList(TimeNumbers.CreateMinutes(popup.Field, popup.Labels), time?.Minutes);
        _seconds = popup.HasSeconds
            ? AddList(TimeNumbers.CreateSeconds(popup.Field, popup.Labels), time?.Seconds)
            : null;
    }

    // In a list, only the items can have the focus. They exist after the first layout.
    public void Focus()
    {
        _hours.List.UpdateLayout();
        _hours.List.ContainerFromIndex(int.Max(0, _hours.List.SelectedIndex))?.Focus(NavigationMethod.Tab);
    }

    private NumberList AddList(TimeNumbers numbers, int? current)
    {
        var list = new NumberList(numbers, current);
        list.List.SelectionChanged += (_, _) =>
        {
            if (Time is { } time)
            {
                TimeChanged?.Invoke(time);
            }
        };
        _panel.Children.Add(list.List);
        return list;
    }

    private sealed class NumberList
    {
        private readonly TimeNumbers _numbers;

        public ListBox List { get; }

        public int First => _numbers.First;

        public int? Number => List.SelectedIndex >= 0
            ? _numbers.Numbers[List.SelectedIndex]
            : null;

        public NumberList(TimeNumbers numbers, int? current)
        {
            const double Space = 4;
            _numbers = numbers;
            List = new ListBox
            {
                Height = ListHeight,
                Margin = new Thickness(0, 0, Space, 0),
                ItemsSource = numbers.Numbers.ConvertAll(numbers.Format),
            };
            AutomationProperties.SetName(List, numbers.Label);
            if (current is { } number)
            {
                List.SelectedIndex = numbers.Numbers.IndexOf(number);
            }

            if (List.SelectedIndex >= 0)
            {
                List.ScrollIntoView(List.SelectedIndex);
            }
        }
    }
}
