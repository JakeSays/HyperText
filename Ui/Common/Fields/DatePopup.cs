using System;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Fields;

// Lets the user choose a date from a calendar, or a time from lists.
internal sealed class DatePopup : FieldPopup
{
    private const int DaysPerWeek = 7;

    private readonly string _initialValue;

    public InputElement Field { get; }

    public FieldLabels Labels { get; }

    // In the form of HTML, or empty
    public string Value { get; private set; }

    // The day that the user has chosen, or null. In a field for months, it is the first one of the
    // month.
    public DateTime? Day { get; private set; }

    // The time of the value at the start, or null
    public TimeSpan? InitialTime { get; }

    // Whether the user chooses a whole month.
    public bool IsMonth => Field.FieldKind is FieldKind.Month;

    public bool HasCalendar => Field.FieldKind is not FieldKind.Time;

    public bool HasTime => Field.FieldKind is FieldKind.Time or FieldKind.LocalDateTime;

    // Whether the time also has a list for the seconds. Most fields do not display them.
    public bool HasSeconds => Field.CountsSeconds;

    // The first and the last day that the attributes of the field allow, or null
    public DateTime? FirstDay => Field.FirstDay;

    public DateTime? LastDay => Field.LastDay;

    // The text of the button for the current date or time
    public string CurrentLabel => Field.FieldKind switch
    {
        FieldKind.Date => Labels.Today,
        FieldKind.Week => Labels.ThisWeek,
        FieldKind.Month => Labels.ThisMonth,
        FieldKind.Time or FieldKind.LocalDateTime => Labels.Now,
        _ => throw new InvalidOperationException("The field does not contain a date."),
    };

    // Whether the attributes of the field allow the current date.
    public bool AllowsCurrent => !HasCalendar || Field.AllowsDay(DateTime.Today);

    public DayOfWeek FirstDayOfWeek => Field.FieldKind is FieldKind.Week
        ? DayOfWeek.Monday
        : Labels.Culture.DateTimeFormat.FirstDayOfWeek;

    // The user has chosen another date. The popup can stay open.
    public event EventHandler? ValueChanged;

    public DatePopup(InputElement field, FieldLabels labels)
    {
        Field = field;
        Labels = labels;
        _initialValue = field.Value;
        Value = _initialValue;
        var moment = field.FindMoment(Value);
        if (HasCalendar)
        {
            Day = moment?.Date;
        }

        if (HasTime)
        {
            InitialTime = moment?.TimeOfDay;
        }
    }

    // Adds days to a date. The result is null outside the years that .NET supports.
    public static DateTime? AddDays(DateTime day, int distance)
    {
        var days = distance < 0
            ? day - DateTime.MinValue
            : DateTime.MaxValue - day;
        return days.TotalDays >= Math.Abs(distance)
            ? day.AddDays(distance)
            : null;
    }

    // Whether the user can choose a day, or the month or week that contains it.
    public bool AllowsDay(DateTime day)
    {
        return Field.AllowsDay(day);
    }

    // Finds the next day that the field allows in the direction of an arrow key. The usual calendar
    // of a toolkit would stop at the first one that is excluded. The method returns false if the
    // key does not have a meaning here.
    public bool FindNextDay(InputKey key, DateTime? start, out DateTime? day)
    {
        day = null;
        int distance;
        switch (key)
        {
            case InputKey.Left:
                distance = -1;
                break;
            case InputKey.Right:
                distance = 1;
                break;
            case InputKey.Up:
                distance = -DaysPerWeek;
                break;
            case InputKey.Down:
                distance = DaysPerWeek;
                break;
            default:
                return false;
        }

        if (AddDays(start ?? DateTime.Today, distance) is { } target)
        {
            day = Field.FindAllowedDay(target, distance > 0);
        }

        return true;
    }

    // The time is that of the lists beside the calendar, or zero.
    public void ChooseDay(DateTime day, TimeSpan time)
    {
        Day = day.Date;
        Choose(Field.FormatMoment(day.Date + time), false);
    }

    // The user has clicked a day, so nothing else is missing unless the field has a time, too.
    public void CompleteDay()
    {
        if (!HasTime)
        {
            Close();
        }
    }

    // While the date is missing, the time is that of the current day.
    public void ChooseTime(TimeSpan time)
    {
        var day = HasCalendar
            ? Day ?? DateTime.Today
            : DateTime.UnixEpoch;
        Choose(Field.FormatMoment(day + time), false);
    }

    // The field usually does not display the seconds.
    public void ChooseCurrent()
    {
        var now = DateTime.Now;
        var seconds = Field.CountsSeconds
            ? now.Second
            : 0;
        var time = new TimeSpan(now.Hour, now.Minute, seconds);
        var moment = Field.FieldKind switch
        {
            FieldKind.Time => DateTime.UnixEpoch + time,
            FieldKind.LocalDateTime => now.Date + time,
            FieldKind.Date or FieldKind.Month or FieldKind.Week => now.Date,
            _ => throw new InvalidOperationException("The field does not contain a date."),
        };
        Choose(Field.FormatMoment(moment), true);
    }

    public void Clear()
    {
        Choose("", true);
    }

    // Processes the keys that close the popup. The Enter key belongs to a button if one has the
    // focus, and to the calendar for months.
    public bool ProcessKey(InputKey key, bool isButton)
    {
        switch (key)
        {
            case InputKey.Escape:
                // The date from before returns.
                Choose(_initialValue, true);
                return true;
            case InputKey.Enter when Field.FieldKind is not FieldKind.Month && !isButton:
                Close();
                return true;
            default:
                return false;
        }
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
}
