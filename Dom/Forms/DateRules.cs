using System;
using System.Globalization;

namespace HyperText.Dom.Forms;

// Dates and times in the forms that HTML uses. The year can have more than four digits, which
// .NET's date types do not support, so this class counts the days itself. All dates follow the
// Gregorian calendar.
internal static class DateRules
{
    public const long MillisecondsPerSecond = 1000;
    public const long MillisecondsPerMinute = 60 * MillisecondsPerSecond;
    public const long MillisecondsPerHour = 60 * MillisecondsPerMinute;
    public const long MillisecondsPerDay = 24 * MillisecondsPerHour;
    public const long MillisecondsPerWeek = DaysPerWeek * MillisecondsPerDay;
    public const int MonthsPerYear = 12;

    // JavaScript does not have later dates: September 13, 275760.
    public const long MaximumTime = 8_640_000_000_000_000;

    private const int DaysPerWeek = 7;
    private const int FirstYearOfNumbers = 1970;
    private const int MinimumYearDigitCount = 4;
    private const int MinutesPerHour = 60;

    // The calendar repeats after 400 years. The calculation starts on March 1 of the year 0.
    private const int YearsPerCycle = 400;
    private const int DaysPerCycle = 146097;
    private const int DaysBefore1970 = 719468;
    private const int YearsPerCentury = 100;
    private const int DaysPerCentury = 36524;
    private const int YearsPerLeapYear = 4;
    private const int DaysPerLeapYears = 1460;
    private const int DaysPerYear = 365;

    // From March on, each five months have the same number of days.
    private const int MonthGroupSize = 5;
    private const int DaysPerMonthGroup = 153;
    private const int FirstMonth = 3;

    // The year that contains the last date.
    private const int MaximumYear = 275760;

    // The first day of 1970 was a Thursday.
    private const int FirstWeekday = 3;

    // The results of the next methods are null if the text is not exactly in the right form.

    // Milliseconds since the beginning of 1970, for a text such as "2026-12-26".
    public static long? ParseDate(string text)
    {
        var reader = new DateReader(text);
        return reader.ReadDate(out var days) && reader.IsAtEnd
            ? Limit(days * MillisecondsPerDay)
            : null;
    }

    // Months since January 1970, for a text such as "2026-12".
    public static long? ParseMonth(string text)
    {
        var reader = new DateReader(text);
        return reader.ReadYear(out var year) && reader.Read('-') && reader.ReadNumber(2, 1, MonthsPerYear, out var month) && reader.IsAtEnd
            ? ((year - FirstYearOfNumbers) * (long)MonthsPerYear) + month - 1
            : null;
    }

    // The start of the week, for a text such as "2026-W52".
    public static long? ParseWeek(string text)
    {
        var reader = new DateReader(text);
        return reader.ReadYear(out var year) && reader.Read('-') && reader.Read('W')
            && reader.ReadNumber(2, 1, CountWeeks(year), out var week) && reader.IsAtEnd
            ? Limit((GetFirstWeek(year) + ((week - 1) * DaysPerWeek)) * MillisecondsPerDay)
            : null;
    }

    // Milliseconds since midnight, for a text such as "23:59" or "23:59:59.999".
    public static long? ParseTime(string text)
    {
        var reader = new DateReader(text);
        return reader.ReadTime(out var time) && reader.IsAtEnd
            ? time
            : null;
    }

    // For a text such as "2026-12-26T10:30". A space instead of the "T" is also valid.
    public static long? ParseDateTime(string text)
    {
        var reader = new DateReader(text);
        return reader.ReadDate(out var days) && (reader.Read('T') || reader.Read(' ')) && reader.ReadTime(out var time) && reader.IsAtEnd
            ? Limit((days * MillisecondsPerDay) + time)
            : null;
    }

    // The results of the next methods are empty if the year would be less than 1 or too large.

    public static string FormatDate(long time)
    {
        GetDate(FloorDivide(time, MillisecondsPerDay), out var year, out var month, out var day);
        return IsValidYear(year)
            ? string.Create(CultureInfo.InvariantCulture, $"{year:0000}-{month:00}-{day:00}")
            : "";
    }

    public static string FormatMonth(long months)
    {
        var year = FirstYearOfNumbers + FloorDivide(months, MonthsPerYear);
        var month = months - (FloorDivide(months, MonthsPerYear) * MonthsPerYear) + 1;
        return IsValidYear(year)
            ? string.Create(CultureInfo.InvariantCulture, $"{year:0000}-{month:00}")
            : "";
    }

    public static string FormatWeek(long time)
    {
        var days = FloorDivide(time, MillisecondsPerDay);

        // The Thursday of a week decides which year it belongs to.
        GetDate(days - GetWeekday(days) + FirstWeekday, out var year, out _, out _);
        if (!IsValidYear(year))
        {
            return "";
        }

        var week = ((days - GetFirstWeek((int)year)) / DaysPerWeek) + 1;
        return string.Create(CultureInfo.InvariantCulture, $"{year:0000}-W{week:00}");
    }

    // The shortest form: seconds and their fraction are only there if they are not zero.
    public static string FormatTime(long time)
    {
        time -= FloorDivide(time, MillisecondsPerDay) * MillisecondsPerDay;
        var text = string.Create(CultureInfo.InvariantCulture, $"{time / MillisecondsPerHour:00}:{time / MillisecondsPerMinute % MinutesPerHour:00}");
        var milliseconds = time % MillisecondsPerMinute;
        if (milliseconds == 0)
        {
            return text;
        }

        text += string.Create(CultureInfo.InvariantCulture, $":{milliseconds / MillisecondsPerSecond:00}");
        return milliseconds % MillisecondsPerSecond == 0
            ? text
            : text + string.Create(CultureInfo.InvariantCulture, $".{milliseconds % MillisecondsPerSecond:000}").TrimEnd('0');
    }

    public static string FormatDateTime(long time)
    {
        var date = FormatDate(time);
        return date is ""
            ? ""
            : $"{date}T{FormatTime(time)}";
    }

    // The month that contains a time, as the number that ParseMonth returns.
    public static long GetMonth(long time)
    {
        GetDate(FloorDivide(time, MillisecondsPerDay), out var year, out var month, out _);
        return ((year - FirstYearOfNumbers) * MonthsPerYear) + month - 1;
    }

    public static long GetStartOfMonth(long months)
    {
        var years = FloorDivide(months, MonthsPerYear);
        return CountDays(FirstYearOfNumbers + years, (int)(months - (years * MonthsPerYear)) + 1, 1) * MillisecondsPerDay;
    }

    private static bool IsValidYear(long year)
    {
        return year is >= 1 and <= MaximumYear;
    }

    private static long? Limit(long time)
    {
        return time <= MaximumTime
            ? time
            : null;
    }

    private static long FloorDivide(long number, long divisor)
    {
        var quotient = number / divisor;
        return number % divisor < 0
            ? quotient - 1
            : quotient;
    }

    // The days since the beginning of 1970. The year starts in March here, so that a leap day is at
    // its end.
    private static long CountDays(long year, int month, int day)
    {
        var shiftedYear = month < FirstMonth
            ? year - 1
            : year;
        var cycle = FloorDivide(shiftedYear, YearsPerCycle);
        var yearOfCycle = shiftedYear - (cycle * YearsPerCycle);
        var shiftedMonth = (month - FirstMonth + MonthsPerYear) % MonthsPerYear;
        return (cycle * DaysPerCycle) + CountDaysOfYears(yearOfCycle) + CountDaysOfMonths(shiftedMonth) + day - 1 - DaysBefore1970;
    }

    private static void GetDate(long days, out long year, out int month, out int day)
    {
        days += DaysBefore1970;
        var cycle = FloorDivide(days, DaysPerCycle);
        var dayOfCycle = days - (cycle * DaysPerCycle);

        // Apart from the leap days, each year has the same length.
        var leapDayCount = (dayOfCycle / DaysPerLeapYears) - (dayOfCycle / DaysPerCentury) + (dayOfCycle / (DaysPerCycle - 1));
        var yearOfCycle = (dayOfCycle - leapDayCount) / DaysPerYear;
        var dayOfYear = dayOfCycle - CountDaysOfYears(yearOfCycle);
        var shiftedMonth = (int)(((MonthGroupSize * dayOfYear) + 2) / DaysPerMonthGroup);
        day = (int)(dayOfYear - CountDaysOfMonths(shiftedMonth)) + 1;
        month = ((shiftedMonth + FirstMonth - 1) % MonthsPerYear) + 1;
        year = yearOfCycle + (cycle * YearsPerCycle);
        if (month < FirstMonth)
        {
            year++;
        }
    }

    private static long CountDaysOfYears(long years)
    {
        return (years * DaysPerYear) + (years / YearsPerLeapYear) - (years / YearsPerCentury);
    }

    private static long CountDaysOfMonths(int months)
    {
        return ((DaysPerMonthGroup * months) + 2) / MonthGroupSize;
    }

    // Monday is 0.
    private static long GetWeekday(long days)
    {
        var weekday = days + FirstWeekday;
        return weekday - (FloorDivide(weekday, DaysPerWeek) * DaysPerWeek);
    }

    // The Monday of the first week, which always contains January 4.
    private static long GetFirstWeek(int year)
    {
        var days = CountDays(year, 1, 4);
        return days - GetWeekday(days);
    }

    private static int CountWeeks(int year)
    {
        return (int)((GetFirstWeek(year + 1) - GetFirstWeek(year)) / DaysPerWeek);
    }

    private static int CountDaysOfMonth(int year, int month)
    {
        return month == MonthsPerYear
            ? 31
            : (int)(CountDays(year, month + 1, 1) - CountDays(year, month, 1));
    }

    // Reads the parts of a date one after another. Each method returns false if the next part is
    // not there.
    private ref struct DateReader
    {
        private ReadOnlySpan<char> _rest;

        public readonly bool IsAtEnd => _rest.IsEmpty;

        public DateReader(string text)
        {
            _rest = text;
        }

        public bool Read(char character)
        {
            if (!_rest.StartsWith(character))
            {
                return false;
            }

            _rest = _rest[1..];
            return true;
        }

        public bool ReadNumber(int digitCount, int minimum, int maximum, out int number)
        {
            number = 0;
            if (_rest.Length < digitCount || _rest[..digitCount].ContainsAnyExceptInRange('0', '9'))
            {
                return false;
            }

            // More digits than a year can have do not fit into the type.
            if (!int.TryParse(_rest[..digitCount], NumberStyles.None, CultureInfo.InvariantCulture, out number))
            {
                return false;
            }

            _rest = _rest[digitCount..];
            return number >= minimum && number <= maximum;
        }

        public bool ReadYear(out int year)
        {
            var digitCount = _rest.IndexOfAnyExceptInRange('0', '9');
            digitCount = digitCount < 0
                ? _rest.Length
                : digitCount;
            year = 0;
            return digitCount >= MinimumYearDigitCount && ReadNumber(digitCount, 1, MaximumYear, out year);
        }

        public bool ReadDate(out long days)
        {
            days = 0;
            if (!ReadYear(out var year)
                || !Read('-')
                || !ReadNumber(2, 1, MonthsPerYear, out var month)
                || !Read('-')
                || !ReadNumber(2, 1, CountDaysOfMonth(year, month), out var day))
            {
                return false;
            }

            days = CountDays(year, month, day);
            return true;
        }

        public bool ReadTime(out long time)
        {
            time = 0;
            if (!ReadNumber(2, 0, 23, out var hour) || !Read(':') || !ReadNumber(2, 0, 59, out var minute))
            {
                return false;
            }

            time = (hour * MillisecondsPerHour) + (minute * MillisecondsPerMinute);
            if (!Read(':'))
            {
                return true;
            }

            if (!ReadNumber(2, 0, 59, out var second))
            {
                return false;
            }

            time += second * MillisecondsPerSecond;
            return !Read('.') || ReadFraction(ref time);
        }

        private bool ReadFraction(ref long time)
        {
            var digitCount = _rest.IndexOfAnyExceptInRange('0', '9');
            digitCount = digitCount < 0
                ? _rest.Length
                : digitCount;
            if (digitCount is 0 or > 3 || !ReadNumber(digitCount, 0, 999, out var fraction))
            {
                return false;
            }

            // One digit means tenths of a second.
            for (var i = digitCount; i < 3; i++)
            {
                fraction *= 10;
            }

            time += fraction;
            return true;
        }
    }
}
