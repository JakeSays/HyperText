using HyperText.Css.Selectors;
using Xunit;

namespace HyperText.Style.Tests.Animations;

// Transitions between two styles of an element
public sealed class TransitionTests
{
    [Fact]
    public void ChangesValueStepByStep()
    {
        using var document = CreateDocument("width: 100px; transition: width 4s linear");

        Change(document, "width: 200px; transition: width 4s linear");
        Assert.Equal("100px", document.GetValue("t", "width"));
        document.MoveTo(1);
        Assert.Equal("125px", document.GetValue("t", "width"));
        document.MoveTo(4);
        Assert.Equal("200px", document.GetValue("t", "width"));
        Assert.Null(document.Engine.Animations.FindNextTime());
    }

    [Fact]
    public void WaitsForDelay()
    {
        using var document = CreateDocument("width: 100px; transition: width 4s linear 2s");

        Change(document, "width: 200px; transition: width 4s linear 2s");
        document.MoveTo(1);
        Assert.Equal("100px", document.GetValue("t", "width"));
        document.MoveTo(4);
        Assert.Equal("150px", document.GetValue("t", "width"));
    }

    [Theory]
    [InlineData("width", "125px", "20px")]
    [InlineData("all", "125px", "12.5px")]
    [InlineData("none", "200px", "20px")]
    [InlineData("height", "200px", "12.5px")]
    [InlineData("height, inline-size", "125px", "12.5px")]
    public void OnlyListedPropertiesTakeTime(string properties, string width, string height)
    {
        var transition = $"transition: linear 4s; transition-property: {properties}";
        using var document = CreateDocument($"width: 100px; height: 10px; {transition}");

        Change(document, $"width: 200px; height: 20px; {transition}");
        document.MoveTo(1);

        Assert.Equal(width, document.GetValue("t", "width"));
        Assert.Equal(height, document.GetValue("t", "height"));
    }

    // The way back only lasts as long as the way until then.
    [Fact]
    public void WayBackIsShorter()
    {
        const string Transition = "transition: width 4s linear";
        using var document = CreateDocument($"width: 100px; {Transition}");

        Change(document, $"width: 200px; {Transition}");
        document.MoveTo(1);
        Change(document, $"width: 100px; {Transition}");
        document.MoveTo(1.5);
        Assert.Equal("112.5px", document.GetValue("t", "width"));
        document.MoveTo(2);

        Assert.Equal("100px", document.GetValue("t", "width"));
    }

    [Fact]
    public void OtherTargetStartsFromCurrentValue()
    {
        const string Transition = "transition: width 4s linear";
        using var document = CreateDocument($"width: 100px; {Transition}");

        Change(document, $"width: 200px; {Transition}");
        document.MoveTo(2);
        Change(document, $"width: 350px; {Transition}");
        document.MoveTo(4);

        Assert.Equal("250px", document.GetValue("t", "width"));
    }

    [Theory]
    [InlineData("", "right")]
    [InlineData("allow-discrete", "left")]
    public void WordsOnlyChangeInTheMiddleOnRequest(string behavior, string expected)
    {
        var transition = $"transition: float 4s linear {behavior}";
        using var document = CreateDocument($"float: left; {transition}");

        Change(document, $"float: right; {transition}");
        document.MoveTo(1);
        Assert.Equal(expected, document.GetValue("t", "float"));
        document.MoveTo(3);

        Assert.Equal("right", document.GetValue("t", "float"));
    }

    [Theory]
    [InlineData("", "200px")]
    [InlineData("interpolate-size: allow-keywords;", "auto")]
    public void WordForSizeNeedsPermission(string permission, string expected)
    {
        var transition = $"{permission} transition: width 4s linear";
        using var document = CreateDocument($"width: auto; {transition}");

        Change(document, $"width: 200px; {transition}");

        // The computed value is a calculation, whose result comes from the layout.
        var value = document.GetValue("t", "width");
        Assert.True(value == expected || value.Contains(expected));
    }

    [Fact]
    public void NewElementDoesNotStartTransition()
    {
        using var document = CreateDocument("display: none; width: 100px; transition: width 4s linear");

        Change(document, "width: 200px; transition: width 4s linear");

        Assert.Equal("200px", document.GetValue("t", "width"));
    }

    [Fact]
    public void NewElementUsesStartingStyle()
    {
        const string Rules = "<style>p { opacity: 1; transition: opacity 4s linear; } @starting-style { p { opacity: 0; } }</style>";
        using var document = new StyledDocument($"{Rules}<p id=t>x", playsAnimations: true);

        Assert.Equal("0", document.GetValue("t", "opacity"));
        document.MoveTo(1);
        Assert.Equal("0.25", document.GetValue("t", "opacity"));
        document.MoveTo(4);

        Assert.Equal("1", document.GetValue("t", "opacity"));
    }

    [Fact]
    public void StartingStyleOnlyCountsForTransitions()
    {
        using var document = new StyledDocument("<style>@starting-style { p { opacity: 0; } }</style><p id=t>x", playsAnimations: true);

        Assert.Equal("1", document.GetValue("t", "opacity"));
    }

    [Fact]
    public void PartUsesStartingStyle()
    {
        const string Rules = "p::before { content: 'x'; width: 40px; transition: width 4s linear; @starting-style { width: 0px; } }";
        using var document = new StyledDocument($"<style>{Rules}</style><p id=t>x", playsAnimations: true);

        document.MoveTo(1);

        Assert.Equal("10px", document.FindPartValue("t", CssPseudoElement.Before, "width"));
    }

    // The color of the child would follow that of its parent with a delay otherwise.
    [Fact]
    public void InheritedTransitionDoesNotStartAnother()
    {
        const string Rule = "<style>* { transition: color 4s linear; }</style>";
        using var document = new StyledDocument($"{Rule}<div id=t style='color: rgb(0, 0, 0)'><b id=c>x</b></div>", playsAnimations: true);

        Change(document, "color: rgb(200, 0, 0)");
        document.MoveTo(2);
        Assert.Equal("rgb(100, 0, 0)", document.GetValue("t", "color"));
        Assert.Equal("rgb(100, 0, 0)", document.GetValue("c", "color"));
        document.MoveTo(4);

        Assert.Equal("rgb(200, 0, 0)", document.GetValue("c", "color"));
        Assert.Null(document.Engine.Animations.FindNextTime());
    }

    [Theory]
    [InlineData("@property --size { syntax: '<length>'; inherits: false; initial-value: 0px; }", "12.5px")]
    [InlineData("", "20px")]
    public void CustomPropertyNeedsType(string registration, string expected)
    {
        const string Transition = "width: var(--size); transition: --size 4s linear";
        using var document = CreateDocument($"--size: 10px; {Transition}", registration);

        Change(document, $"--size: 20px; {Transition}");
        document.MoveTo(1);

        Assert.Equal(expected, document.GetValue("t", "width"));
    }

    [Fact]
    public void OtherStyleSheetDoesNotStartTransition()
    {
        using var document = CreateDocument("transition: width 4s linear", "div { width: 100px; }");

        document.Engine.ChangeUserSheet("div { width: 200px !important; }");
        document.Update();

        Assert.Equal("200px", document.GetValue("t", "width"));
    }

    [Fact]
    public void WithoutClockNewValueAppliesAtOnce()
    {
        using var document = new StyledDocument("<p id=t style='width: 100px; transition: width 4s'>x");

        Change(document, "width: 200px; transition: width 4s");

        Assert.Equal("200px", document.GetValue("t", "width"));
    }

    private static StyledDocument CreateDocument(string style, string rules = "")
    {
        return new StyledDocument($"<style>{rules}</style><div id=t style=\"{style}\">x</div>", playsAnimations: true);
    }

    private static void Change(StyledDocument document, string style)
    {
        document.Find("t").SetAttribute("style", style);
        document.Update();
    }
}
