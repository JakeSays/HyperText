using System;
using System.Globalization;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class InputElementTests
{
    // The cases are from the published tests for each type.
    [Theory]
    [InlineData("text", "a\r\nb\nc", "abc")]
    [InlineData("search", " a\n", " a")]
    [InlineData("url", " http://a.example \n", "http://a.example")]
    [InlineData("email", " a@b.example\r", "a@b.example")]
    [InlineData("password", "a\rb", "ab")]
    [InlineData("date", "2026-02-28", "2026-02-28")]
    [InlineData("date", "2026-02-29", "")]
    [InlineData("month", "2026-13", "")]
    [InlineData("week", "2026-W53", "2026-W53")]
    [InlineData("time", "24:00", "")]
    [InlineData("time", "12:30:05.120", "12:30:05.120")]
    [InlineData("datetime-local", "2026-01-02 10:20:00.000", "2026-01-02T10:20")]
    [InlineData("number", "+1", "")]
    [InlineData("number", "1.", "")]
    [InlineData("number", " 1", "")]
    [InlineData("number", "-.5e3", "-.5e3")]
    [InlineData("number", "abc", "")]
    [InlineData("color", "#ABCDEF", "#abcdef")]
    [InlineData("color", "red", "#000000")]
    [InlineData("range", "abc", "50")]
    [InlineData("range", "200", "100")]
    [InlineData("range", "1.0", "1.0")]
    [InlineData("hidden", "a\nb", "a\nb")]
    [InlineData("checkbox", "a\nb", "a\nb")]
    public void TheTypeDecidesWhichValuesAreValid(string type, string value, string expected)
    {
        var input = Create(type);
        input.Value = value;
        Assert.Equal(expected, input.Value);

        var fromAttribute = Create(type);
        fromAttribute.SetAttribute("value", value);
        Assert.Equal(expected, fromAttribute.Value);
        Assert.Equal(value, fromAttribute.DefaultValue);
    }

    // The steps of a range begin at the value in the markup.
    [Fact]
    public void ARangeOnlyHasValuesOnItsSteps()
    {
        var input = Create("range");
        input.Value = "33.4";
        Assert.Equal("33", input.Value);
        input.Reset();
        input.DefaultValue = "33.4";
        Assert.Equal("33.4", input.Value);
        input.Value = "35";
        Assert.Equal("35.4", input.Value);
    }

    [Fact]
    public void TheAttributeOnlyCountsUntilTheFirstChange()
    {
        var input = new Page("<input id=x value=a>").FindElement<InputElement>();
        Assert.Equal("a", input.Value);
        input.DefaultValue = "b";
        Assert.Equal("b", input.Value);
        input.Value = "c";
        input.DefaultValue = "d";
        Assert.Equal("c", input.Value);
        Assert.Equal("d", input.GetAttribute("value"));
        var copy = (InputElement)input.Clone(false);
        Assert.Equal("c", copy.Value);
        input.Reset();
        Assert.Equal("d", input.Value);
    }

    [Fact]
    public void AButtonShowsItsAttribute()
    {
        var input = Create("submit");
        Assert.Equal("", input.Value);
        input.Value = "Send";
        Assert.Equal("Send", input.GetAttribute("value"));
        Assert.Equal("on", Create("checkbox").Value);
    }

    [Theory]
    [InlineData("text", "hidden", "a", "a")]
    [InlineData("text", "number", "a", "")]
    [InlineData("text", "number", "7", "7")]
    [InlineData("text", "checkbox", "a", "a")]
    [InlineData("range", "text", "10", "10")]
    public void AValueCanSurviveAnotherType(string oldType, string newType, string value, string expected)
    {
        var input = Create(oldType);
        input.Value = value;
        input.Type = newType;
        Assert.Equal(expected, input.Value);
    }

    [Fact]
    public void AFieldForFilesOnlyShowsTheName()
    {
        var input = Create("file");
        Assert.Equal("", input.Value);
        input.Files = [new HostFile("a.txt", "text/plain", "abc"u8.ToArray()), new HostFile("b.txt", "", default)];
        Assert.Equal("C:\\fakepath\\a.txt", input.Value);
        Assert.Equal(DomErrorKind.InvalidState, Assert.Throws<DomException>(() => input.Value = "x").Kind);
        input.Value = "";
        Assert.True(input.Files.IsEmpty);

        var text = Create("text");
        text.Files = [new HostFile("a.txt", "", default)];
        Assert.True(text.Files.IsEmpty);
    }

    [Theory]
    [InlineData("date", "2026-12-26", 1_798_243_200_000)]
    [InlineData("month", "2026-12", 683)]
    [InlineData("week", "1970-W01", -259_200_000)]
    [InlineData("time", "00:01", 60_000)]
    [InlineData("datetime-local", "1970-01-01T00:00:01.5", 1_500)]
    [InlineData("number", "1.5", 1.5)]
    [InlineData("number", "1e2", 100)]
    [InlineData("range", "7", 7)]
    [InlineData("date", "", double.NaN)]
    [InlineData("text", "5", double.NaN)]
    public void AValueCanBeANumber(string type, string value, double expected)
    {
        var input = Create(type);
        input.Value = value;
        Assert.Equal(expected, input.ValueAsNumber);
    }

    [Theory]
    [InlineData("date", 86_400_000, "1970-01-02")]
    [InlineData("date", 8.64e15, "275760-09-13")]
    [InlineData("date", 1e300, "")]
    [InlineData("month", -1, "1969-12")]
    [InlineData("week", 0, "1970-W01")]
    [InlineData("time", 86_460_000, "00:01")]
    [InlineData("datetime-local", 1_001, "1970-01-01T00:00:01.001")]
    [InlineData("number", 0.1, "0.1")]
    [InlineData("number", 1e21, "1e+21")]
    [InlineData("number", double.NaN, "")]
    public void ANumberCanBeAValue(string type, double number, string expected)
    {
        var input = Create(type);
        input.ValueAsNumber = number;
        Assert.Equal(expected, input.Value);
    }

    [Fact]
    public void OnlySomeTypesHaveANumber()
    {
        Assert.Throws<DomException>(() => Create("text").ValueAsNumber = 1);
        Assert.Throws<ArgumentOutOfRangeException>(() => Create("number").ValueAsNumber = double.PositiveInfinity);
        Assert.Throws<DomException>(() => Create("datetime-local").ValueAsDate = DateTime.UnixEpoch);
        Assert.Throws<DomException>(() => Create("number").ValueAsDate = null);
    }

    [Theory]
    [InlineData("date", "2026-12-26", "2026-12-26T00:00:00")]
    [InlineData("month", "2026-12", "2026-12-01T00:00:00")]
    [InlineData("week", "2026-W01", "2025-12-29T00:00:00")]
    [InlineData("time", "10:30", "1970-01-01T10:30:00")]
    public void AValueCanBeADate(string type, string value, string expected)
    {
        var date = DateTime.Parse(expected, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
        var input = Create(type);
        Assert.Null(input.ValueAsDate);
        input.ValueAsDate = date;
        Assert.Equal(value, input.Value);
        Assert.Equal(date, input.ValueAsDate);
        input.ValueAsDate = null;
        Assert.Equal("", input.Value);
    }

    // From the published tests for "stepUp" and "stepDown".
    [Theory]
    [InlineData("number", "1", null, null, null, 1, "2")]
    [InlineData("number", "1", null, null, "3", 1, "3")]
    [InlineData("number", "", null, null, null, 1, "1")]
    [InlineData("number", "0.1", null, null, "0.1", 2, "0.3")]
    [InlineData("number", "10", null, "11", null, 5, "11")]
    [InlineData("number", "10", null, "11", null, 0, "10")]
    [InlineData("number", "12", null, "11", null, 1, "12")]
    [InlineData("number", "1", "0", null, "2", 1, "2")]
    [InlineData("number", "3", "0", null, "2", -1, "2")]
    [InlineData("number", "1", "5", "2", null, 1, "1")]
    [InlineData("date", "2026-12-31", null, null, null, 1, "2027-01-01")]
    [InlineData("date", "2026-12-31", null, null, "7", -1, "2026-12-24")]
    [InlineData("month", "2026-12", null, null, null, 2, "2027-02")]
    [InlineData("week", "2026-W53", null, null, null, 1, "2027-W01")]
    [InlineData("time", "10:00", null, null, null, 1, "10:01")]
    [InlineData("time", "10:00", null, null, "1", 1, "10:00:01")]
    [InlineData("range", "50", null, null, "20", 1, "80")]
    public void AValueMovesInSteps(string type, string value, string? minimum, string? maximum, string? step, int count, string expected)
    {
        var input = Create(type);
        SetIfPresent(input, "min", minimum);
        SetIfPresent(input, "max", maximum);
        SetIfPresent(input, "step", step);
        input.Value = value;
        if (count < 0)
        {
            input.StepDown(-count);
        }
        else
        {
            input.StepUp(count);
        }

        Assert.Equal(expected, input.Value);
    }

    [Fact]
    public void SomeFieldsDoNotHaveSteps()
    {
        var input = Create("number");
        input.SetAttribute("step", "ANY");
        Assert.Throws<DomException>(() => input.StepUp());
        Assert.Throws<DomException>(() => Create("text").StepDown());
    }

    [Fact]
    public void TheSelectionIsAtTheStartFirst()
    {
        var input = new Page("<input id=x value=foo>").FindElement<InputElement>();
        Assert.Equal(0, input.SelectionStart);
        Assert.Equal(0, input.SelectionEnd);
        input.Value = "foo";
        Assert.Equal(0, input.SelectionEnd);
        input.Value = "Foo";
        Assert.Equal(3, input.SelectionStart);
        Assert.Equal(3, input.SelectionEnd);
        Assert.Equal(SelectionDirection.None, input.SelectionDirection);
    }

    [Theory]
    [InlineData(1, 3, 1, 3)]
    [InlineData(3, 1, 1, 1)]
    [InlineData(2, 100, 2, 6)]
    [InlineData(100, 100, 6, 6)]
    public void TheSelectionStaysInsideOfTheText(int start, int end, int expectedStart, int expectedEnd)
    {
        var input = Create("text");
        input.Value = "foobar";
        input.SetSelectionRange(start, end, SelectionDirection.Backward);
        Assert.Equal(expectedStart, input.SelectionStart);
        Assert.Equal(expectedEnd, input.SelectionEnd);
        Assert.Equal(SelectionDirection.Backward, input.SelectionDirection);
    }

    // From the published tests for "setRangeText".
    [Theory]
    [InlineData("ABC", 0, 0, ReplacementSelection.Preserve, "ABC0123456789", 5, 8)]
    [InlineData("ABC", 0, 3, ReplacementSelection.Preserve, "ABC3456789", 0, 5)]
    [InlineData("ABC", 2, 8, ReplacementSelection.Preserve, "01ABC89", 2, 5)]
    [InlineData("ABC", 9, 10, ReplacementSelection.Preserve, "012345678ABC", 2, 5)]
    [InlineData("A", 3, 4, ReplacementSelection.Preserve, "012A456789", 2, 5)]
    [InlineData("ABC", 2, 8, ReplacementSelection.Select, "01ABC89", 2, 5)]
    [InlineData("ABC", 2, 8, ReplacementSelection.Start, "01ABC89", 2, 2)]
    [InlineData("ABC", 2, 8, ReplacementSelection.End, "01ABC89", 5, 5)]
    [InlineData("ABC", 20, 30, ReplacementSelection.Select, "0123456789ABC", 10, 13)]
    public void APartOfTheTextCanBeReplaced(string replacement, int start, int end, ReplacementSelection selection, string expected, int expectedStart, int expectedEnd)
    {
        var input = Create("text");
        input.Value = "0123456789";
        input.SetSelectionRange(2, 5);
        input.SetRangeText(replacement, start, end, selection);
        Assert.Equal(expected, input.Value);
        Assert.Equal(expectedStart, input.SelectionStart);
        Assert.Equal(expectedEnd, input.SelectionEnd);
    }

    [Fact]
    public void AFieldForNumbersDoesNotHaveASelection()
    {
        var input = Create("number");
        input.Select();
        Assert.Null(input.SelectionStart);
        Assert.Null(input.SelectionDirection);
        Assert.Throws<DomException>(() => input.SelectionStart = 0);
        Assert.Throws<DomException>(() => input.SetRangeText("1"));
        Assert.Throws<DomException>(() => Create("text").SetRangeText("1", 1, 0));
    }

    [Fact]
    public void ANewSelectionCausesOneEvent()
    {
        var page = new Page("<input id=x value=foobar><textarea id=y>abc</textarea>");
        page.Record("select", "selectionchange");
        var input = page.FindElement<InputElement>();
        input.Select();
        input.SetSelectionRange(1, 2);
        Assert.Equal("select x, selectionchange x", page.FlushEvents());
        input.SetSelectionRange(1, 2);
        Assert.Equal("", page.FlushEvents());
        page.FindElement<TextAreaElement>("y").Value = "x";
        Assert.Equal("selectionchange y", page.FlushEvents());
    }

    [Theory]
    [InlineData(null, "", "")]
    [InlineData("on", "on", "")]
    [InlineData("OFF", "off", "")]
    [InlineData("on off", "", "")]
    [InlineData("  EMAIL ", "email", "email")]
    [InlineData("home email", "home email", "home email")]
    [InlineData("home name", "", "")]
    [InlineData("shipping street-address", "shipping street-address", "shipping street-address")]
    [InlineData("section-Blue  billing work tel", "section-blue billing work tel", "section-blue billing work tel")]
    [InlineData("billing section-a name", "", "")]
    [InlineData("a name", "", "")]
    [InlineData("webauthn", "webauthn", "webauthn")]
    [InlineData("username webauthn", "username webauthn", "username webauthn")]
    [InlineData("unknown", "", "")]
    [InlineData("", "", "")]
    public void TheKindOfDataHasAFixedForm(string? value, string expected, string expectedForHidden)
    {
        var input = Create("text");
        SetIfPresent(input, "autocomplete", value);
        Assert.Equal(expected, input.Autocomplete);
        input.Type = "hidden";
        Assert.Equal(expectedForHidden, input.Autocomplete);
    }

    [Fact]
    public void AListOfSuggestionsBelongsToAField()
    {
        var page = new Page("<input id=x list=y><datalist id=y><p><option>a<option>b</p></datalist><div id=z></div>");
        var input = page.FindElement<InputElement>();
        Assert.Same(page.FindElement("y"), input.DataList);
        Assert.Equal(2, input.DataList!.Options.Count);
        input.Type = "password";
        Assert.Null(input.DataList);
        input.Type = "text";
        input.SetAttribute("list", "z");
        Assert.Null(input.DataList);
    }

    private static InputElement Create(string type)
    {
        var input = (InputElement)new Document().CreateElement(HtmlTag.Input);
        input.Type = type;
        return input;
    }

    private static void SetIfPresent(Element element, string attribute, string? value)
    {
        if (value is not null)
        {
            element.SetAttribute(attribute, value);
        }
    }
}
