using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Drawing;
using System.Globalization;
using HyperText.Dom.Elements;
using HyperText.Parsing;
using HyperText.Style.Selectors;
using HyperText.Ui.Common.Fields;
using HyperText.Ui.Common.Input;
using Xunit;

namespace HyperText.Ui.Common.Tests.Fields;

// The rules of the popups for dates, times and colors, which are the same with every toolkit
public sealed class PopupTests
{
    private static readonly FieldLabels Labels = new() { Culture = CultureInfo.InvariantCulture };

    [Fact]
    public void ArrowKeysFindNextAllowedDay()
    {
        var popup = new DatePopup(CreateField("type=date value=2026-12-30 max=2026-12-31"), Labels);
        Assert.True(popup.FindNextDay(InputKey.Right, popup.Day, out var day));
        Assert.Equal(new DateTime(2026, 12, 31), day);
        Assert.True(popup.FindNextDay(InputKey.Right, day, out var laterDay));
        Assert.Null(laterDay);
        Assert.True(popup.FindNextDay(InputKey.Up, day, out var earlierDay));
        Assert.Equal(new DateTime(2026, 12, 24), earlierDay);
        Assert.False(popup.FindNextDay(InputKey.Space, day, out _));
    }

    [Fact]
    public void DayKeepsTimeOfLists()
    {
        var popup = new DatePopup(CreateField("type=datetime-local value=2026-12-30T10:15"), Labels);
        var isClosed = Follow(popup);
        Assert.Equal(new TimeSpan(10, 15, 0), popup.InitialTime);
        popup.ChooseDay(new DateTime(2026, 12, 31), new TimeSpan(11, 30, 0));
        Assert.Equal("2026-12-31T11:30", popup.Value);

        // The user can still choose another time after the click.
        popup.CompleteDay();
        Assert.Empty(isClosed);
        popup.ChooseTime(new TimeSpan(12, 45, 0));
        Assert.Equal("2026-12-31T12:45", popup.Value);
    }

    [Fact]
    public void ClickOnDayClosesPopup()
    {
        var popup = new DatePopup(CreateField("type=date"), Labels);
        var isClosed = Follow(popup);
        popup.ChooseDay(new DateTime(2026, 12, 31), default);
        popup.CompleteDay();
        Assert.Equal("2026-12-31", popup.Value);
        Assert.Single(isClosed);
    }

    [Fact]
    public void EscapeReturnsToFirstDate()
    {
        var popup = new DatePopup(CreateField("type=month value=2026-12"), Labels);
        var isClosed = Follow(popup);
        popup.ChooseDay(new DateTime(2027, 1, 1), default);
        Assert.Equal("2027-01", popup.Value);

        // The calendar chooses a month with this key.
        Assert.False(popup.ProcessKey(InputKey.Enter, false));
        Assert.True(popup.ProcessKey(InputKey.Escape, false));
        Assert.Equal("2026-12", popup.Value);
        Assert.Single(isClosed);
    }

    [Fact]
    public void NumbersFollowLimitsOfField()
    {
        var field = CreateField("type=time min=09:30 max=17:00 step=900");
        Assert.Equal([9, 10, 11, 12, 13, 14, 15, 16, 17], TimeNumbers.CreateHours(field, Labels).Numbers);
        Assert.Equal([0, 15, 30, 45], TimeNumbers.CreateMinutes(field, Labels).Numbers);
    }

    [Fact]
    public void HoursFollowLanguage()
    {
        var labels = new FieldLabels { Culture = CultureInfo.GetCultureInfo("en-US") };
        var hours = TimeNumbers.CreateHours(CreateField("type=time"), labels);
        Assert.StartsWith("1", hours.Format(13), StringComparison.Ordinal);
        Assert.Equal("13", TimeNumbers.CreateHours(CreateField("type=time"), Labels).Format(13));
    }

    [Theory]
    [InlineData("#ff0000", false, "#FF0000")]
    [InlineData("00FF00", false, "#00ff00")]
    [InlineData(" #0000ff80 ", true, "#0000ff80")]
    [InlineData("#0000ff80", false, "#102030")]
    [InlineData("#12345", false, "#102030")]
    [InlineData("#gggggg", false, "#102030")]
    public void CodeHasToBeComplete(string code, bool allowsTransparency, string expectedValue)
    {
        var popup = new ColorPopup("#102030", allowsTransparency, [], Labels);
        popup.ChangeCode(code);
        Assert.Equal(expectedValue, popup.Value, true);
    }

    // The code of the color is less precise, so it must not replace the value.
    [Fact]
    public void SameCodeKeepsPreciseColor()
    {
        const string Value = "color(display-p3 0.5 0.5 0.5)";
        var popup = new ColorPopup(Value, false, [], Labels);
        popup.ChangeCode(popup.Code);
        Assert.Equal(Value, popup.Value);
        popup.ChangeColor(Color.FromArgb(1, 2, 3));
        Assert.Equal("#010203", popup.Value);
    }

    [Fact]
    public void PaletteCoversGrayAndRainbow()
    {
        var palette = new ColorPopup("#000000", false, [], Labels).Palette;
        Assert.Equal(4 * ColorPopup.PaletteWidth, palette.Length);
        Assert.Equal("#000000", palette[0]);
        Assert.Equal("#ffffff", palette[ColorPopup.PaletteWidth - 1]);
        Assert.Contains("#ff0000", palette);
        ImmutableArray<string> suggestions = ["red", "blue"];
        Assert.Equal(suggestions, new ColorPopup("#000000", false, suggestions, Labels).Palette);
    }

    [Fact]
    public void EnterBelongsToButtons()
    {
        var popup = new ColorPopup("#000000", false, [], Labels);
        var isClosed = Follow(popup);
        Assert.False(popup.ProcessKey(InputKey.Enter, true));
        Assert.Empty(isClosed);
        Assert.True(popup.ProcessKey(InputKey.Enter, false));
        Assert.Single(isClosed);
    }

    [Theory]
    [InlineData("image/png", "png")]
    [InlineData(".TXT, .md", "TXT md")]
    [InlineData("*/*", "")]
    [InlineData(".a*b", "")]
    public void FilterContainsExtensions(string accept, string expectedExtensions)
    {
        Assert.Equal(expectedExtensions, string.Join(' ', FileFilter.Create(accept, Labels)?.Extensions ?? []));
    }

    private static InputElement CreateField(string attributes)
    {
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument($"<input {attributes}>", TestContext.Current.CancellationToken).Document;
        return Assert.IsType<InputElement>(document.QuerySelector("input"));
    }

    // Contains an entry for each time the program closes the popup.
    private static List<bool> Follow(FieldPopup popup)
    {
        var closings = new List<bool>();
        popup.Closing += (_, _) => closings.Add(true);
        return closings;
    }
}
