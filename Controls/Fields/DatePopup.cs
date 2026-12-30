using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using HyperText.Dom.Forms;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Controls.Fields;

// Lets the user choose a date from a calendar, or a time from lists.
internal sealed class DatePopup
{
    private const double Space = 8;

    private readonly InputElement _field;
    private readonly string _initialValue;
    private readonly FieldPopup _popup;

    // Null for a field that only contains a time
    private readonly DateCalendar? _calendar;

    // Null for a field that only contains a date
    private readonly TimeLists? _times;

    // In the form of HTML, or empty
    public string Value { get; private set; }

    // The user has chosen another date. The popup can stay open.
    public event EventHandler? ValueChanged;

    public event EventHandler? Closed
    {
        add => _popup.Closed += value;
        remove => _popup.Closed -= value;
    }

    public DatePopup(Control control, Rect area, InputElement field, FieldLabels labels)
    {
        _field = field;
        _initialValue = field.Value;
        Value = _initialValue;
        var moment = field.FindMoment(Value);
        var kind = field.FieldKind;
        var choices = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Space };
        if (kind is not FieldKind.Time)
        {
            _calendar = new DateCalendar(field, labels, moment);
            _calendar.DayChanged += (_, _) => ChooseDay();
            _calendar.Completed += (_, _) => CompleteDay();
            choices.Children.Add(_calendar.Control);
        }

        if (kind is FieldKind.Time or FieldKind.LocalDateTime)
        {
            _times = new TimeLists(field, labels);
            _times.Show(moment?.TimeOfDay);
            _times.TimeChanged += (_, _) => ChooseTime();
            choices.Children.Add(_times.Content);
        }

        var clearButton = new Button { Content = labels.ClearDate };
        clearButton.Click += (_, _) => Choose("", true);
        var currentButton = new Button
        {
            Content = FindCurrentLabel(kind, labels),
            HorizontalAlignment = HorizontalAlignment.Right,
            IsEnabled = kind is FieldKind.Time || field.AllowsDay(DateTime.Today),
        };
        currentButton.Click += (_, _) => ChooseNow();
        var buttons = new DockPanel { Children = { clearButton, currentButton } };
        var panel = new StackPanel { Margin = new Thickness(Space), Spacing = Space, Children = { choices, buttons } };
        panel.AddHandler(Avalonia.Input.InputElement.KeyDownEvent, (_, e) => ProcessKey(e), RoutingStrategies.Tunnel);
        _popup = new FieldPopup(control, area, panel, true);
    }

    public void Open()
    {
        _popup.Open();
        if (_calendar is not null)
        {
            _calendar.Control.Focus(NavigationMethod.Tab);
        }
        else
        {
            _times?.Focus();
        }
    }

    public void Close()
    {
        _popup.Close();
    }

    private static string FindCurrentLabel(FieldKind kind, FieldLabels labels)
    {
        return kind switch
        {
            FieldKind.Date => labels.Today,
            FieldKind.Week => labels.ThisWeek,
            FieldKind.Month => labels.ThisMonth,
            FieldKind.Time or FieldKind.LocalDateTime => labels.Now,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The field does not contain a date."),
        };
    }

    private void ChooseDay()
    {
        if (_calendar?.Day is { } day)
        {
            Choose(_field.FormatMoment(day + (_times?.Time ?? default)), false);
        }
    }

    // The user still has to choose the time if the field has one.
    private void CompleteDay()
    {
        if (_times is null)
        {
            Close();
        }
    }

    // While the date is missing, the time is that of the current day.
    private void ChooseTime()
    {
        if (_times?.Time is { } time)
        {
            var day = _calendar is null
                ? DateTime.UnixEpoch
                : _calendar.Day ?? DateTime.Today;
            Choose(_field.FormatMoment(day + time), false);
        }
    }

    // The field usually does not display the seconds.
    private void ChooseNow()
    {
        var now = DateTime.Now;
        var seconds = _field.CountsSeconds
            ? now.Second
            : 0;
        var time = new TimeSpan(now.Hour, now.Minute, seconds);
        var moment = _field.FieldKind switch
        {
            FieldKind.Time => DateTime.UnixEpoch + time,
            FieldKind.LocalDateTime => now.Date + time,
            FieldKind.Date or FieldKind.Month or FieldKind.Week => now.Date,
            _ => throw new InvalidOperationException("The field does not contain a date."),
        };
        Choose(_field.FormatMoment(moment), true);
    }

    private void Choose(string value, bool closes)
    {
        if (value != Value)
        {
            Value = value;
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }

        if (closes)
        {
            Close();
        }
    }

    // The Escape key returns to the date from before.
    private void ProcessKey(KeyEventArgs e)
    {
        if (e.Key is Key.Escape)
        {
            e.Handled = true;
            Choose(_initialValue, true);
        }
        else if (e.Key is Key.Enter && _field.FieldKind is not FieldKind.Month && e.Source is not Button)
        {
            e.Handled = true;
            Close();
        }
        else if (_calendar is { Control.IsKeyboardFocusWithin: true })
        {
            e.Handled = _calendar.ProcessKey(e);
        }
    }
}
