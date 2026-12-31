using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using HyperText.Dom.Forms;
using Calendar = Avalonia.Controls.Calendar;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Controls.Fields;

// The calendar for a date field. The user cannot choose the days, weeks and months that the
// attributes of the field exclude.
internal sealed class DateCalendar
{
    private const int DaysPerWeek = 7;

    private readonly InputElement _field;

    public Calendar Control { get; }

    // The day that the user has chosen, or null. In a field for months, it is the first one of the
    // month.
    public DateTime? Day { get; private set; }

    // The user has chosen another day with the mouse or the keyboard.
    public event EventHandler? DayChanged;

    // The user does not have to choose anything else.
    public event EventHandler? Completed;

    // The moment is that of the current value, or null.
    public DateCalendar(InputElement field, FieldLabels labels, DateTime? moment)
    {
        _field = field;
        Day = moment?.Date;
        var isMonth = field.FieldKind is FieldKind.Month;
        Control = new Calendar
        {
            // This is not the default, but the calendar only processes its keys with the focus.
            Focusable = true,
            SelectionMode = CalendarSelectionMode.SingleDate,
            FirstDayOfWeek = field.FieldKind is FieldKind.Week
                ? DayOfWeek.Monday
                : labels.Culture.DateTimeFormat.FirstDayOfWeek,
            DisplayDateStart = field.FirstDay,
            DisplayDateEnd = field.LastDay,
            DisplayMode = isMonth
                ? CalendarMode.Year
                : CalendarMode.Month,
        };
        if (Day is { } day)
        {
            Control.DisplayDate = day;
            Control.SelectedDate = day;
        }

        if (isMonth)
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
        Control.AddHandler(Avalonia.Input.InputElement.PointerReleasedEvent, (_, e) => CompleteClick(e), RoutingStrategies.Bubble, true);
    }

    // Goes to the next possible day. The calendar itself would stop at the first one that is
    // excluded. The result is true if the calendar uses the key.
    public bool ProcessKey(KeyEventArgs e)
    {
        if (_field.FieldKind is FieldKind.Month || Control.DisplayMode is not CalendarMode.Month || e.KeyModifiers is not KeyModifiers.None)
        {
            return false;
        }

        int distance;
        switch (e.Key)
        {
            case Key.Left:
                distance = -1;
                break;
            case Key.Right:
                distance = 1;
                break;
            case Key.Up:
                distance = -DaysPerWeek;
                break;
            case Key.Down:
                distance = DaysPerWeek;
                break;
            default:
                return false;
        }

        if (AddDays(Control.SelectedDate ?? DateTime.Today, distance) is { } day && _field.FindAllowedDay(day, distance > 0) is { } allowedDay)
        {
            Control.SelectedDate = allowedDay;
            Control.DisplayDate = allowedDay;
        }

        return true;
    }

    private static DateTime? AddDays(DateTime day, int distance)
    {
        var days = distance < 0
            ? day - DateTime.MinValue
            : DateTime.MaxValue - day;
        return days.TotalDays >= Math.Abs(distance)
            ? day.AddDays(distance)
            : null;
    }

    // Excludes days of the visible month, and of the weeks around it. The current value stays
    // possible, because the calendar cannot display it otherwise.
    private void ExcludeDays()
    {
        const int VisibleDayCount = 8 * DaysPerWeek;
        Control.BlackoutDates.Clear();
        var month = new DateTime(Control.DisplayDate.Year, Control.DisplayDate.Month, 1);
        for (var i = -DaysPerWeek; i < VisibleDayCount; i++)
        {
            if (AddDays(month, i) is { } day && day != Control.SelectedDate?.Date && !_field.AllowsDay(day))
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
                button.IsEnabled = _field.AllowsDay(month);
            }
        }
    }

    private void ChooseDay()
    {
        if (Control.SelectedDate is { } day)
        {
            Day = day.Date;
            DayChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    // The Enter key can also choose a month that is excluded.
    private void ChooseMonth(CalendarMode mode)
    {
        if (mode is not CalendarMode.Month)
        {
            return;
        }

        if (!_field.AllowsDay(Control.DisplayDate))
        {
            Control.DisplayMode = CalendarMode.Year;
            return;
        }

        Day = Control.DisplayDate.Date;
        DayChanged?.Invoke(this, EventArgs.Empty);
        Completed?.Invoke(this, EventArgs.Empty);
    }

    private void CompleteClick(PointerReleasedEventArgs e)
    {
        if ((e.Source as Visual)?.FindAncestorOfType<CalendarDayButton>(true) is { DataContext: DateTime day } && !Control.BlackoutDates.Contains(day))
        {
            Completed?.Invoke(this, EventArgs.Empty);
        }
    }
}
