using System;
using System.Globalization;
using HyperText.Dom.Forms;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class DateRulesTests
{
    [Fact]
    public void EveryDayHasItsNumber()
    {
        var first = new DateTime(1970, 1, 1);
        for (var date = new DateTime(1, 1, 1); date < new DateTime(2401, 1, 1); date = date.AddDays(1))
        {
            var time = (long)(date - first).TotalMilliseconds;
            var text = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            Assert.Equal(time, DateRules.ParseDate(text));
            Assert.Equal(text, DateRules.FormatDate(time));
        }
    }

    [Fact]
    public void EveryWeekHasItsNumber()
    {
        for (var date = new DateTime(1995, 1, 2); date < new DateTime(2030, 1, 1); date = date.AddDays(7))
        {
            var time = (long)(date - DateTime.UnixEpoch).TotalMilliseconds;
            var text = string.Create(CultureInfo.InvariantCulture, $"{ISOWeek.GetYear(date):0000}-W{ISOWeek.GetWeekOfYear(date):00}");
            Assert.Equal(time, DateRules.ParseWeek(text));
            Assert.Equal(text, DateRules.FormatWeek(time));
            Assert.Equal(text, DateRules.FormatWeek(time + (6 * DateRules.MillisecondsPerDay)));
        }
    }

    [Theory]
    [InlineData("0000-01-01")]
    [InlineData("26-01-01")]
    [InlineData("2026-1-01")]
    [InlineData("2026-13-01")]
    [InlineData("2026-02-29")]
    [InlineData("2026-01-01 ")]
    [InlineData("+2026-01-01")]
    [InlineData("275760-09-14")]
    [InlineData("99999999999999999999-01-01")]
    public void OtherDatesAreNotValid(string text)
    {
        Assert.Null(DateRules.ParseDate(text));
    }

    [Theory]
    [InlineData("275760-09-13", 8640000000000000)]
    [InlineData("12345-01-02", 327403468800000)]
    public void AYearCanHaveMoreThanFourDigits(string text, long expected)
    {
        Assert.Equal(expected, DateRules.ParseDate(text));
        Assert.Equal(text, DateRules.FormatDate(expected));
    }

    [Theory]
    [InlineData("1970-01", 0L)]
    [InlineData("2026-12", 683L)]
    [InlineData("1969-12", -1L)]
    [InlineData("0001-01", -23628L)]
    public void AMonthIsANumber(string text, long expected)
    {
        Assert.Equal(expected, DateRules.ParseMonth(text));
        Assert.Equal(text, DateRules.FormatMonth(expected));
        Assert.Equal(expected, DateRules.GetMonth(DateRules.GetStartOfMonth(expected)));
        Assert.Equal(DateRules.ParseDate($"{text}-01"), DateRules.GetStartOfMonth(expected));
    }

    [Theory]
    [InlineData("2025-W53")]
    [InlineData("2026-W00")]
    [InlineData("2026-54")]
    [InlineData("2026-w01")]
    public void OtherWeeksAreNotValid(string text)
    {
        Assert.Null(DateRules.ParseWeek(text));
    }

    [Theory]
    [InlineData("00:00", 0L, "00:00")]
    [InlineData("23:59", 86340000L, "23:59")]
    [InlineData("12:30:00", 45000000L, "12:30")]
    [InlineData("12:30:05", 45005000L, "12:30:05")]
    [InlineData("12:30:05.0", 45005000L, "12:30:05")]
    [InlineData("12:30:05.5", 45005500L, "12:30:05.5")]
    [InlineData("12:30:00.007", 45000007L, "12:30:00.007")]
    public void ATimeCanHaveSeconds(string text, long expected, string shortText)
    {
        Assert.Equal(expected, DateRules.ParseTime(text));
        Assert.Equal(shortText, DateRules.FormatTime(expected));
        Assert.Equal(expected + DateRules.MillisecondsPerDay, DateRules.ParseDateTime($"1970-01-02 {text}"));
        Assert.Equal($"1970-01-02T{shortText}", DateRules.FormatDateTime(expected + DateRules.MillisecondsPerDay));
    }

    [Theory]
    [InlineData("24:00")]
    [InlineData("12:60")]
    [InlineData("12:30:60")]
    [InlineData("1:30")]
    [InlineData("12:30:")]
    [InlineData("12:30:05.")]
    [InlineData("12:30:05.0001")]
    [InlineData("12:30Z")]
    public void OtherTimesAreNotValid(string text)
    {
        Assert.Null(DateRules.ParseTime(text));
        Assert.Null(DateRules.ParseDateTime($"2026-01-01T{text}"));
    }
}
