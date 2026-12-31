using System;
using System.Collections.Immutable;
using System.Globalization;

namespace HyperText.Dom.Forms;

// The numbers in a field for a date or a time. Some of them can be missing while the user fills out
// the field.
internal sealed class DateParts
{
    private const int Noon = 12;

    private static readonly int PartCount = Enum.GetValues<DatePart>().Length;

    private readonly FieldKind _kind;

    // The number for each part, or null. The hour is only here in its form with two halves of the
    // day.
    private readonly ImmutableArray<int?> _numbers;

    // Whether the field also displays the seconds of a time.
    public bool HasSeconds { get; }

    public bool HasMilliseconds { get; }

    public bool IsEmpty => !_numbers.AsSpan().ContainsAnyExcept((int?)null);

    private DateParts(FieldKind kind, ImmutableArray<int?> numbers, bool hasSeconds, bool hasMilliseconds)
    {
        _kind = kind;
        _numbers = numbers;
        HasSeconds = hasSeconds;
        HasMilliseconds = hasMilliseconds;
    }

    // The value has to be valid or empty.
    public static DateParts Parse(FieldKind kind, string value, bool hasSeconds, bool hasMilliseconds)
    {
        const int YearIndex = 0;
        const int SecondIndex = 1;
        const int DayIndex = 2;
        var empty = new DateParts(kind, ImmutableArray.Create(new int?[PartCount]), hasSeconds, hasMilliseconds);
        if (value.Length == 0)
        {
            return empty;
        }

        if (kind is FieldKind.Time)
        {
            return empty.AddTime(value);
        }

        var timeStart = value.AsSpan().IndexOfAny('T', ' ');
        var date = timeStart < 0
            ? value
            : value[..timeStart];
        var numbers = date.Replace("W", "", StringComparison.Ordinal).Split('-');
        var secondPart = kind is FieldKind.Week
            ? DatePart.Week
            : DatePart.Month;
        var result = empty.With(DatePart.Year, ParseNumber(numbers[YearIndex])).With(secondPart, ParseNumber(numbers[SecondIndex]));
        if (numbers.Length > DayIndex)
        {
            result = result.With(DatePart.Day, ParseNumber(numbers[DayIndex]));
        }

        return timeStart < 0
            ? result
            : result.AddTime(value[(timeStart + 1)..]);
    }

    // The result is null if the number is missing.
    public int? Find(DatePart part)
    {
        return part is DatePart.Hour
            ? (_numbers[(int)DatePart.HourOfHalf] % Noon) + (_numbers[(int)DatePart.DayHalf] * Noon)
            : _numbers[(int)part];
    }

    // The same date with another number. If it is null, the part is missing afterward.
    public DateParts With(DatePart part, int? number)
    {
        if (part is DatePart.Hour)
        {
            return With(DatePart.DayHalf, number / Noon).With(DatePart.HourOfHalf, ((number + Noon - 1) % Noon) + 1);
        }

        return new DateParts(_kind, _numbers.SetItem((int)part, number), HasSeconds, HasMilliseconds);
    }

    // The value in the form of HTML. It is empty if a number is missing. A date such as
    // "2026-02-31" is still possible.
    public string Format()
    {
        switch (_kind)
        {
            case FieldKind.Date:
                return FormatDate();
            case FieldKind.Month:
                return Find(DatePart.Year) is { } year && Find(DatePart.Month) is { } month
                    ? string.Create(CultureInfo.InvariantCulture, $"{year:0000}-{month:00}")
                    : "";
            case FieldKind.Week:
                return Find(DatePart.Year) is { } yearOfWeek && Find(DatePart.Week) is { } week
                    ? string.Create(CultureInfo.InvariantCulture, $"{yearOfWeek:0000}-W{week:00}")
                    : "";
            case FieldKind.Time:
                return FormatTime();
            case FieldKind.LocalDateTime:
                var date = FormatDate();
                var time = FormatTime();
                return date.Length > 0 && time.Length > 0
                    ? $"{date}T{time}"
                    : "";
            default:
                throw new InvalidOperationException($"The field '{_kind}' does not contain a date.");
        }
    }

    private static int ParseNumber(string text)
    {
        return int.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);
    }

    private DateParts AddTime(string text)
    {
        const int UnitsPerNextOne = 60;
        if (DateRules.ParseTime(text) is not { } time)
        {
            return this;
        }

        var result = With(DatePart.Hour, (int)(time / DateRules.MillisecondsPerHour))
            .With(DatePart.Minute, (int)(time / DateRules.MillisecondsPerMinute % UnitsPerNextOne));
        if (HasSeconds)
        {
            result = result.With(DatePart.Second, (int)(time / DateRules.MillisecondsPerSecond % UnitsPerNextOne));
        }

        return HasMilliseconds
            ? result.With(DatePart.Millisecond, (int)(time % DateRules.MillisecondsPerSecond))
            : result;
    }

    private string FormatDate()
    {
        return Find(DatePart.Year) is { } year && Find(DatePart.Month) is { } month && Find(DatePart.Day) is { } day
            ? string.Create(CultureInfo.InvariantCulture, $"{year:0000}-{month:00}-{day:00}")
            : "";
    }

    private string FormatTime()
    {
        var second = HasSeconds
            ? Find(DatePart.Second)
            : 0;
        var millisecond = HasMilliseconds
            ? Find(DatePart.Millisecond)
            : 0;
        var time = (Find(DatePart.Hour) * DateRules.MillisecondsPerHour)
            + (Find(DatePart.Minute) * DateRules.MillisecondsPerMinute)
            + (second * DateRules.MillisecondsPerSecond)
            + millisecond;
        return time is { } milliseconds
            ? DateRules.FormatTime(milliseconds)
            : "";
    }
}
