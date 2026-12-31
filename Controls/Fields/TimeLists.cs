using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using HyperText.Dom.Forms;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Controls.Fields;

// Lets the user choose a time from lists with the hours, the minutes, and perhaps the seconds.
internal sealed class TimeLists
{
    private const int HourCount = 24;
    private const int SixtiethCount = 60;
    private const double ListHeight = 220;

    private readonly StackPanel _panel = new() { Orientation = Orientation.Horizontal };
    private readonly NumberList _hours;
    private readonly NumberList _minutes;

    // Null if the field does not display the seconds
    private readonly NumberList? _seconds;

    private bool _isUpdating;

    public Control Content => _panel;

    // Null until the user has chosen the first number. All others start with their first number
    // then.
    public TimeSpan? Time => _hours.Number is null && _minutes.Number is null && _seconds?.Number is null
        ? null
        : new TimeSpan(_hours.Number ?? _hours.First, _minutes.Number ?? _minutes.First, _seconds?.Number ?? _seconds?.First ?? 0);

    public event EventHandler? TimeChanged;

    public TimeLists(InputElement field, FieldLabels labels)
    {
        _hours = AddList(field, DatePart.Hour, HourCount, labels.Hours, CreateHourFormat(labels.Culture));
        _minutes = AddList(field, DatePart.Minute, SixtiethCount, labels.Minutes, FormatNumber);
        _seconds = field.CountsSeconds
            ? AddList(field, DatePart.Second, SixtiethCount, labels.Seconds, FormatNumber)
            : null;
    }

    public void Show(TimeSpan? time)
    {
        _isUpdating = true;
        _hours.Number = time?.Hours;
        _minutes.Number = time?.Minutes;
        _seconds?.Number = time?.Seconds;
        _isUpdating = false;
    }

    // In a list, only the items can have the focus. They exist after the first layout.
    public void Focus()
    {
        _hours.List.UpdateLayout();
        _hours.List.ContainerFromIndex(int.Max(0, _hours.List.SelectedIndex))?.Focus(NavigationMethod.Tab);
    }

    // In some languages, the hours go from 1 to 12, and a word stands for the half of the day.
    private static Func<int, string> CreateHourFormat(CultureInfo culture)
    {
        const string HourWithHalf = "h tt";
        return culture.DateTimeFormat.ShortTimePattern.Contains('H', StringComparison.Ordinal)
            ? FormatNumber
            : hour => new TimeOnly(hour, 0).ToString(HourWithHalf, culture);
    }

    private static string FormatNumber(int number)
    {
        return number.ToString("00", CultureInfo.InvariantCulture);
    }

    private NumberList AddList(InputElement field, DatePart unit, int count, string label, Func<int, string> format)
    {
        var minimum = 0;
        var maximum = count - 1;
        field.LimitPart(unit, ref minimum, ref maximum);
        var step = field.FindPartStep(unit, out var stepBase);
        var numbers = new List<int>();
        for (var number = minimum; number <= maximum; number++)
        {
            if ((number - stepBase) % step == 0)
            {
                numbers.Add(number);
            }
        }

        var list = new NumberList(numbers, format);
        AutomationProperties.SetName(list.List, label);
        list.List.SelectionChanged += (_, _) =>
        {
            if (!_isUpdating)
            {
                TimeChanged?.Invoke(this, EventArgs.Empty);
            }
        };
        _panel.Children.Add(list.List);
        return list;
    }

    private sealed class NumberList
    {
        private readonly List<int> _numbers;

        public ListBox List { get; }

        public int First => _numbers.Count == 0
            ? 0
            : _numbers[0];

        public int? Number
        {
            get => List.SelectedIndex >= 0
                ? _numbers[List.SelectedIndex]
                : null;
            set
            {
                List.SelectedIndex = value is { } number
                    ? _numbers.IndexOf(number)
                    : -1;
                if (List.SelectedIndex >= 0)
                {
                    List.ScrollIntoView(List.SelectedIndex);
                }
            }
        }

        public NumberList(List<int> numbers, Func<int, string> format)
        {
            const double Space = 4;
            _numbers = numbers;
            List = new ListBox { Height = ListHeight, Margin = new Thickness(0, 0, Space, 0), ItemsSource = numbers.ConvertAll(number => format(number)) };
        }
    }
}
