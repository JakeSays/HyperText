using System;
using System.Collections.Generic;
using System.Globalization;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;

namespace HyperText.Ui.Common.Fields;

// The hours, the minutes or the seconds that the user can choose for a field
internal sealed class TimeNumbers
{
    private const int HourCount = 24;
    private const int SixtiethCount = 60;

    private readonly Func<int, string> _format;

    // For screen readers
    public string Label { get; }

    public List<int> Numbers { get; } = [];

    public int First => Numbers.Count == 0
        ? 0
        : Numbers[0];

    private TimeNumbers(InputElement field, DatePart part, int count, string label, Func<int, string> format)
    {
        Label = label;
        _format = format;
        var minimum = 0;
        var maximum = count - 1;
        field.LimitPart(part, ref minimum, ref maximum);
        var step = field.FindPartStep(part, out var stepBase);
        for (var number = minimum; number <= maximum; number++)
        {
            if ((number - stepBase) % step == 0)
            {
                Numbers.Add(number);
            }
        }
    }

    public static TimeNumbers CreateHours(InputElement field, FieldLabels labels)
    {
        return new TimeNumbers(field, DatePart.Hour, HourCount, labels.Hours, CreateHourFormat(labels.Culture));
    }

    public static TimeNumbers CreateMinutes(InputElement field, FieldLabels labels)
    {
        return new TimeNumbers(field, DatePart.Minute, SixtiethCount, labels.Minutes, FormatNumber);
    }

    public static TimeNumbers CreateSeconds(InputElement field, FieldLabels labels)
    {
        return new TimeNumbers(field, DatePart.Second, SixtiethCount, labels.Seconds, FormatNumber);
    }

    public string Format(int number)
    {
        return _format(number);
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
}
