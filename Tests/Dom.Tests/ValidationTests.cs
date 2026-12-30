using System;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class ValidationTests
{
    [Theory]
    [InlineData("<input id=x required>", ValidityProblems.ValueMissing)]
    [InlineData("<input id=x required value=a>", ValidityProblems.None)]
    [InlineData("<input id=x required type=range>", ValidityProblems.None)]
    [InlineData("<input id=x required type=checkbox>", ValidityProblems.ValueMissing)]
    [InlineData("<input id=x required type=file>", ValidityProblems.ValueMissing)]
    [InlineData("<input type=radio name=n required><input type=radio name=n id=x>", ValidityProblems.ValueMissing)]
    [InlineData("<input type=radio name=n required><input type=radio name=n id=x checked>", ValidityProblems.None)]
    [InlineData("<textarea id=x required></textarea>", ValidityProblems.ValueMissing)]
    [InlineData("<select id=x required><option value=''>choose<option>a</select>", ValidityProblems.ValueMissing)]
    [InlineData("<select id=x required><option value=''>choose<option selected>a</select>", ValidityProblems.None)]
    [InlineData("<select id=x required multiple><option>a</select>", ValidityProblems.ValueMissing)]
    [InlineData("<input id=x type=url value=a>", ValidityProblems.TypeMismatch)]
    [InlineData("<input id=x type=url value=a:b>", ValidityProblems.None)]
    [InlineData("<input id=x type=email value=a@b>", ValidityProblems.None)]
    [InlineData("<input id=x type=email value=a@b..c>", ValidityProblems.TypeMismatch)]
    [InlineData("<input id=x type=email value='a@b,c@d'>", ValidityProblems.TypeMismatch)]
    [InlineData("<input id=x type=email value='a@b, c@d' multiple>", ValidityProblems.None)]
    [InlineData("<input id=x type=email value='a@b,' multiple>", ValidityProblems.TypeMismatch)]
    [InlineData("<input id=x type=number min=5 value=4>", ValidityProblems.RangeUnderflow)]
    [InlineData("<input id=x type=number max=5 value=6>", ValidityProblems.RangeOverflow)]
    [InlineData("<input id=x type=number step=2 value=3 min=0>", ValidityProblems.StepMismatch)]
    [InlineData("<input id=x type=number step=any value=0.123>", ValidityProblems.None)]
    [InlineData("<input id=x type=number step=0.1 min=0 value=0.3>", ValidityProblems.None)]
    [InlineData("<input id=x type=date max=2026-01-01 value=2026-01-02>", ValidityProblems.RangeOverflow)]
    [InlineData("<input id=x type=time min=23:00 max=01:00 value=12:00>", ValidityProblems.RangeUnderflow | ValidityProblems.RangeOverflow)]
    [InlineData("<input id=x type=time min=23:00 max=01:00 value=00:30>", ValidityProblems.None)]
    public void AValueCanBeWrong(string markup, ValidityProblems expected)
    {
        var field = new Page(markup).FindElement<FormFieldElement>();
        Assert.Equal(expected, field.Validity);
        Assert.Equal(expected is ValidityProblems.None, field.CheckValidity());
        Assert.Equal(expected is ValidityProblems.None, field.ValidationMessage is "");
    }

    // The patterns are regular expressions of JavaScript with the flag "v".
    [Theory]
    [InlineData("[a-c]+", "abc", true)]
    [InlineData("[a-c]+", "abcd", false)]
    [InlineData("a|b", "ab", false)]
    [InlineData("\\d{2}", "\u0661\u0662", false)]
    [InlineData("\\w+", "\u00E4", false)]
    [InlineData("[^a]", "\uD83D\uDE00", true)]
    [InlineData(".", "\uD83D\uDE00", true)]
    [InlineData("\\p{L}+", "\u00E4b", true)]
    [InlineData("\\p{Lu}", "a", false)]
    [InlineData("\\u{1F600}", "\uD83D\uDE00", true)]
    [InlineData("[\\w--[a-c]]", "b", false)]
    [InlineData("[\\w--[a-c]]", "d", true)]
    [InlineData("[[a-z]&&[aeiou]]", "e", true)]
    [InlineData("[[a-z]&&[aeiou]]", "b", false)]
    [InlineData("(?<year>\\d{4})-\\k<year>", "2026-2026", true)]
    [InlineData("(a)?b\\1", "b", true)]
    [InlineData("a$b", "a$b", false)]
    [InlineData("(", "x", true)]
    [InlineData("\\-", "x", true)]
    public void APatternHasToMatchTheWholeValue(string pattern, string value, bool expected)
    {
        var input = new Page("<input id=x>").FindElement<InputElement>();
        input.Pattern = pattern;
        input.Value = value;
        Assert.Equal(expected, input.Validity is ValidityProblems.None);
    }

    [Fact]
    public void TheHostLimitsPatterns()
    {
        var input = new Page("<input id=x>").FindElement<InputElement>();
        input.Pattern = "((((a))))";
        input.Value = "b";
        Assert.Equal(ValidityProblems.PatternMismatch, input.Validity);
        input.Document.Host = new PatternHost(4, TimeSpan.FromSeconds(1));
        Assert.Equal(ValidityProblems.None, input.Validity);
        input.Document.Host = new PatternHost(5, TimeSpan.FromSeconds(1));
        Assert.Equal(ValidityProblems.PatternMismatch, input.Validity);

        // This comparison would need years.
        input.Document.Host = new PatternHost(5, TimeSpan.FromMilliseconds(20));
        input.Pattern = "(a+)+";
        input.Value = $"{new string('a', 60)}b";
        Assert.Equal(ValidityProblems.None, input.Validity);
    }

    [Theory]
    [InlineData("input")]
    [InlineData("textarea")]
    public void OnlyAUserCanTypeTooMuch(string tag)
    {
        var field = new Page($"<{tag} id=x minlength=2 maxlength=4></{tag}>").FindElement<TextFieldElement>();
        field.Value = "a";
        Assert.Equal(ValidityProblems.None, field.Validity);
        field.ChangeValueByUser("a");
        field.ChangeValueByUser("b");
        Assert.Equal(ValidityProblems.TooShort, field.Validity);
        field.ChangeValueByUser("abcde");
        Assert.Equal(ValidityProblems.TooLong, field.Validity);
        field.ChangeValueByUser("");
        Assert.Equal(ValidityProblems.None, field.Validity);
    }

    [Theory]
    [InlineData("<input id=x required disabled>")]
    [InlineData("<input id=x required readonly>")]
    [InlineData("<fieldset disabled><input id=x required></fieldset>")]
    [InlineData("<datalist><input id=x required></datalist>")]
    [InlineData("<input id=x type=hidden>")]
    [InlineData("<button id=x type=button></button>")]
    [InlineData("<output id=x></output>")]
    [InlineData("<object id=x></object>")]
    [InlineData("<fieldset id=x></fieldset>")]
    public void SomeFieldsAreNotChecked(string markup)
    {
        var field = new Page(markup).FindElement<FormFieldElement>();
        field.SetCustomValidity("wrong");
        Assert.False(field.WillValidate);
        Assert.True(field.CheckValidity());
        Assert.Equal("", field.ValidationMessage);
    }

    [Fact]
    public void CodeCanDeclareAValueToBeWrong()
    {
        var page = new Page("<form id=f><input id=x><input id=y required></form>");
        var input = page.FindElement<InputElement>();
        page.Record("invalid");
        input.SetCustomValidity("a\r\nb");
        Assert.Equal(ValidityProblems.CustomError, input.Validity);
        Assert.Equal("a\nb", input.ValidationMessage);
        Assert.False(input.CheckValidity());
        Assert.Equal("invalid x", page.FlushEvents());
        Assert.False(page.FindElement<FormElement>("f").ReportValidity());
        Assert.Equal("invalid x, invalid y", page.FlushEvents());
        Assert.Equal(["invalid x"], page.Host.Requests);
        Assert.False(page.FindElement<FormElement>("f").CheckValidity());
        Assert.Single(page.Host.Requests);
        input.SetCustomValidity("");
        Assert.True(input.CheckValidity());
    }

    [Fact]
    public void AListenerCanReportTheProblemItself()
    {
        var page = new Page("<form id=f><input id=x required><input id=y required></form>");
        page.FindElement().AddEventListener("invalid", dispatchedEvent => dispatchedEvent.PreventDefault());
        Assert.False(page.FindElement<InputElement>().ReportValidity());
        Assert.False(page.FindElement<FormElement>("f").ReportValidity());
        Assert.Equal(["invalid y"], page.Host.Requests);
    }

    [Fact]
    public void TheHostChoosesTheText()
    {
        var page = new Page("<input id=x required>");
        var input = page.FindElement<InputElement>();
        Assert.Equal("ValueMissing!", input.ValidationMessage);
        page.Document.Host = null;
        Assert.NotEqual("ValueMissing!", input.ValidationMessage);
        Assert.NotEqual("", input.ValidationMessage);
    }
}
