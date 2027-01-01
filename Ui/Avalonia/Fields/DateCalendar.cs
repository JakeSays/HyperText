using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using HyperText.Ui.Common.Fields;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Avalonia.Fields;

// The calendar for a date field. The user cannot choose the days, weeks and months that the
// attributes of the field exclude.
internal sealed class DateCalendar
{
    private readonly DatePopup _popup;

    public Calendar Control { get; }

    // The user has chosen another day with the mouse or the keyboard.
    public event Action<DateTime>? DayChanged;

    public DateCalendar(DatePopup popup)
    {
        _popup = popup;
        Control = new Calendar
        {
            // This is not the default, but the calendar only processes its keys with the focus.
            Focusable = true,
            SelectionMode = CalendarSelectionMode.SingleDate,
            FirstDayOfWeek = popup.FirstDayOfWeek,
            DisplayDateStart = popup.FirstDay,
            DisplayDateEnd = popup.LastDay,
            DisplayMode = popup.IsMonth
                ? CalendarMode.Year
                : CalendarMode.Month,
        };
        if (popup.Day is { } day)
        {
            Control.DisplayDate = day;
            Control.SelectedDate = day;
        }

        if (popup.IsMonth)
        {
            // The calendar would display the days of the chosen month now.
            Control.DisplayModeChanged += (_, e) => ChooseMonth(e.NewMode);
            Control.LayoutUpdated += (_, _) => ExcludeMonths();
            return;
        }

        ExcludeDays();
        Control.DisplayDateChanged += (_, _) => ExcludeDays();

        // The arrow keys also change the date, so only a click completes the choice.
        Control.SelectedDatesChanged += (_, _) => ChooseDay();
        Control.AddHandler(InputElement.PointerReleasedEvent, (_, e) => CompleteClick(e), RoutingStrategies.Bubble, true);
    }

    // Goes to the next possible day. The calendar itself would stop at the first one that is
    // excluded. The result is true if the calendar uses the key.
    public bool ProcessKey(KeyInput keyInput)
    {
        if (_popup.IsMonth
            || Control.DisplayMode is not CalendarMode.Month
            || keyInput.Modifiers is not InputModifiers.None
            || !_popup.FindNextDay(keyInput.Key, Control.SelectedDate, out var day))
        {
            return false;
        }

        if (day is { } allowedDay)
        {
            Control.SelectedDate = allowedDay;
            Control.DisplayDate = allowedDay;
        }

        return true;
    }

    // Excludes days of the visible month, and of the weeks around it. The current value stays
    // possible, because the calendar cannot display it otherwise.
    private void ExcludeDays()
    {
        const int DaysPerWeek = 7;
        const int VisibleDayCount = 8 * DaysPerWeek;
        Control.BlackoutDates.Clear();
        var month = new DateTime(Control.DisplayDate.Year, Control.DisplayDate.Month, 1);
        for (var i = -DaysPerWeek; i < VisibleDayCount; i++)
        {
            if (DatePopup.AddDays(month, i) is { } day && day != Control.SelectedDate?.Date && !_popup.AllowsDay(day))
            {
                Control.BlackoutDates.Add(new CalendarDateRange(day));
            }
        }
    }

    // The buttons for the months of a year. The calendar uses them again for the next year.
    private void ExcludeMonths()
    {
        if (Control.DisplayMode is not CalendarMode.Year)
        {
            return;
        }

        foreach (var button in Control.GetVisualDescendants().OfType<CalendarButton>())
        {
            if (button.DataContext is DateTime month)
            {
                button.IsEnabled = _popup.AllowsDay(month);
            }
        }
    }

    private void ChooseDay()
    {
        if (Control.SelectedDate is { } day)
        {
            DayChanged?.Invoke(day.Date);
        }
    }

    // The Enter key can also choose a month that is excluded.
    private void ChooseMonth(CalendarMode mode)
    {
        if (mode is not CalendarMode.Month)
        {
            return;
        }

        if (!_popup.AllowsDay(Control.DisplayDate))
        {
            Control.DisplayMode = CalendarMode.Year;
            return;
        }

        DayChanged?.Invoke(Control.DisplayDate.Date);
        _popup.CompleteDay();
    }

    private void CompleteClick(PointerReleasedEventArgs e)
    {
        if ((e.Source as Visual)?.FindAncestorOfType<CalendarDayButton>(true) is { DataContext: DateTime day } && !Control.BlackoutDates.Contains(day))
        {
            _popup.CompleteDay();
        }
    }
}
