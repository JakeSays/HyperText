using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using Xunit;

namespace HyperText.Dom.Tests;

// Dates that the user fills out part by part
public sealed class DatePartsTests
{
    [Theory]
    [InlineData("date", "2026-12-28", false)]
    [InlineData("date", "12026-01-02", false)]
    [InlineData("month", "2026-12", false)]
    [InlineData("week", "2026-W53", false)]
    [InlineData("time", "23:59", false)]
    [InlineData("time", "00:00:05.5", true)]
    [InlineData("datetime-local", "2026-12-28T12:30", false)]
    [InlineData("datetime-local", "2026-12-28T00:30:15", true)]
    public void ValueSurvivesParts(string type, string value, bool hasSeconds)
    {
        var kind = FieldRules.GetKind(type);
        Assert.Equal(value, DateParts.Parse(kind, value, hasSeconds, hasSeconds).Format());
    }

    [Theory]
    [InlineData(0, 12, 0)]
    [InlineData(11, 11, 0)]
    [InlineData(12, 12, 1)]
    [InlineData(23, 11, 1)]
    public void HoursHaveTwoForms(int hour, int hourOfHalf, int half)
    {
        var parts = DateParts.Parse(FieldKind.Time, "", false, false);
        Assert.True(parts.IsEmpty);
        var fromHour = parts.With(DatePart.Hour, hour);
        Assert.Equal(hourOfHalf, fromHour.Find(DatePart.HourOfHalf));
        Assert.Equal(half, fromHour.Find(DatePart.DayHalf));
        var fromHalves = parts.With(DatePart.HourOfHalf, hourOfHalf);
        Assert.Null(fromHalves.Find(DatePart.Hour));
        Assert.Equal(hour, fromHalves.With(DatePart.DayHalf, half).Find(DatePart.Hour));
        Assert.Null(fromHour.With(DatePart.Hour, null).Find(DatePart.DayHalf));
    }

    // The field remembers what is there already, but its value stays empty.
    [Fact]
    public void IncompleteDateIsBadInput()
    {
        var input = Create("date");
        var parts = input.DateParts.With(DatePart.Year, 2026).With(DatePart.Month, 2);
        Assert.False(input.ChangeDateByUser(parts));
        Assert.Equal("", input.Value);
        Assert.Equal(ValidityProblems.BadInput, input.Validity);
        Assert.Equal(2, input.DateParts.Find(DatePart.Month));
        Assert.True(input.ChangeDateByUser(input.DateParts.With(DatePart.Day, 28)));
        Assert.Equal("2026-02-28", input.Value);
        Assert.Equal(ValidityProblems.None, input.Validity);
        Assert.True(input.ChangeDateByUser(input.DateParts.With(DatePart.Day, 30)));
        Assert.Equal(ValidityProblems.BadInput, input.Validity);

        // The document replaces everything.
        input.Value = "2025-01-01";
        Assert.Equal(2025, input.DateParts.Find(DatePart.Year));
        input.Reset();
        Assert.True(input.DateParts.IsEmpty);
    }

    [Fact]
    public void LimitsReduceParts()
    {
        var input = Create("date");
        input.SetAttribute("min", "2026-03-10");
        input.SetAttribute("max", "2026-05-20");
        Assert.Equal("2026 to 2026", FindRange(input, DatePart.Year, 1, 9999));
        Assert.Equal("3 to 5", FindRange(input, DatePart.Month, 1, 12));
        Assert.Equal("1 to 31", FindRange(input, DatePart.Day, 1, 31));
        input.SetAttribute("max", "2026-03-20");
        Assert.Equal("10 to 20", FindRange(input, DatePart.Day, 1, 31));

        // This range includes midnight.
        var time = Create("time");
        time.SetAttribute("min", "22:00");
        time.SetAttribute("max", "06:00");
        Assert.Equal("0 to 23", FindRange(time, DatePart.Hour, 0, 23));
    }

    [Theory]
    [InlineData("900", "", DatePart.Minute, 15, 0)]
    [InlineData("900", "10:05", DatePart.Minute, 15, 5)]
    [InlineData("7200", "", DatePart.Hour, 2, 0)]
    [InlineData("7200", "", DatePart.Minute, 60, 0)]
    [InlineData("420", "", DatePart.Minute, 1, 0)]
    [InlineData("10", "", DatePart.Second, 10, 0)]
    [InlineData("any", "", DatePart.Minute, 1, 0)]
    internal void StepAppliesToParts(string step, string minimum, DatePart part, int expectedStep, int expectedBase)
    {
        var input = Create("time");
        input.SetAttribute("step", step);
        input.SetAttribute("min", minimum);
        Assert.Equal(expectedStep, input.FindPartStep(part, out var stepBase));
        Assert.Equal(expectedBase, stepBase);
    }

    [Fact]
    public void SliderStopsAtSteps()
    {
        var input = Create("range");
        input.SetAttribute("max", "10");
        input.SetAttribute("step", "4");
        Assert.True(input.MoveSliderTo(1));
        Assert.Equal("8", input.Value);
        Assert.False(input.MoveSliderTo(1));
        Assert.True(input.MoveSliderBySteps(-1, false));
        Assert.Equal("4", input.Value);

        // If any value is possible, a key moves by a hundredth.
        input.SetAttribute("step", "any");
        Assert.True(input.MoveSliderBySteps(1, false));
        Assert.Equal("4.1", input.Value);
        Assert.True(input.MoveSliderBySteps(1, true));
        Assert.Equal("5.1", input.Value);
    }

    private static string FindRange(InputElement input, DatePart part, int minimum, int maximum)
    {
        input.LimitPart(part, ref minimum, ref maximum);
        return $"{minimum} to {maximum}";
    }

    private static InputElement Create(string type)
    {
        var input = (InputElement)new Document().CreateElement("input");
        input.Type = type;
        return input;
    }
}
