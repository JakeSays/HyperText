using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Style.Environment;
using HyperText.Style.Selectors;
using HyperText.Style.Values;
using Xunit;

namespace HyperText.Style.Tests.Animations;

// Animations of "@keyframes" rules
public sealed class AnimationTests
{
    private const string Fade = "@keyframes fade { from { opacity: 0; } to { opacity: 1; } }";

    [Fact]
    public void ChangesValueWithTime()
    {
        using var document = CreateDocument(Fade, "animation: fade 4s linear");

        Assert.Equal("0", document.GetValue("t", "opacity"));
        document.MoveTo(1);
        Assert.Equal("0.25", document.GetValue("t", "opacity"));
        document.MoveTo(3);
        Assert.Equal("0.75", document.GetValue("t", "opacity"));
    }

    [Theory]
    [InlineData("none", "0.1", "0.1")]
    [InlineData("backwards", "0", "0.1")]
    [InlineData("forwards", "0.1", "1")]
    [InlineData("both", "0", "1")]
    public void FillModeDecidesAboutTimeBeforeAndAfter(string fillMode, string before, string after)
    {
        using var document = CreateDocument(Fade, $"opacity: 0.1; animation: fade 2s linear 1s {fillMode}");

        Assert.Equal(before, document.GetValue("t", "opacity"));
        document.MoveTo(2);
        Assert.Equal("0.5", document.GetValue("t", "opacity"));
        document.MoveTo(5);
        Assert.Equal(after, document.GetValue("t", "opacity"));
    }

    [Theory]
    [InlineData("normal", "0.25", "0.25")]
    [InlineData("reverse", "0.75", "0.75")]
    [InlineData("alternate", "0.25", "0.75")]
    [InlineData("alternate-reverse", "0.75", "0.25")]
    public void RepeatsInDirection(string direction, string first, string second)
    {
        using var document = CreateDocument(Fade, $"animation: fade 4s linear infinite {direction}");

        document.MoveTo(1);
        Assert.Equal(first, document.GetValue("t", "opacity"));
        document.MoveTo(5);
        Assert.Equal(second, document.GetValue("t", "opacity"));
    }

    [Fact]
    public void FinishesInTheMiddleOfRepetition()
    {
        using var document = CreateDocument(Fade, "animation: fade 4s linear 2.5 forwards");

        document.MoveTo(100);

        Assert.Equal("0.5", document.GetValue("t", "opacity"));
    }

    [Fact]
    public void StepsApplyTheirOwnCurves()
    {
        const string Rule = "@keyframes move { 0% { left: 0px; animation-timing-function: steps(2, end); } 50% { left: 100px; } 100% { left: 200px; } }";
        using var document = CreateDocument(Rule, "animation: move 4s linear");

        document.MoveTo(0.9);
        Assert.Equal("0px", document.GetValue("t", "left"));
        document.MoveTo(1.1);
        Assert.Equal("50px", document.GetValue("t", "left"));
        document.MoveTo(3);
        Assert.Equal("150px", document.GetValue("t", "left"));
    }

    [Fact]
    public void MissingStepsUseValueOfElement()
    {
        using var document = CreateDocument("@keyframes grow { 50% { width: 100px; } }", "width: 20px; animation: grow 4s linear");

        document.MoveTo(1);
        Assert.Equal("60px", document.GetValue("t", "width"));
        document.MoveTo(3);
        Assert.Equal("60px", document.GetValue("t", "width"));
    }

    [Fact]
    public void ImportantDeclarationWins()
    {
        using var document = CreateDocument(Fade, "opacity: 0.3 !important; animation: fade 4s linear");

        document.MoveTo(1);

        Assert.Equal("0.3", document.GetValue("t", "opacity"));
    }

    [Fact]
    public void LaterAnimationWins()
    {
        const string Rules = "@keyframes first { from, to { width: 1px; height: 1px; } } @keyframes second { from, to { width: 2px; } }";
        using var document = CreateDocument(Rules, "animation: first 4s, second 4s");

        Assert.Equal("2px", document.GetValue("t", "width"));
        Assert.Equal("1px", document.GetValue("t", "height"));
    }

    [Theory]
    [InlineData("add", "110px")]
    [InlineData("accumulate", "110px")]
    [InlineData("replace", "10px")]
    public void CombinesValueWithThatOfElement(string composition, string expected)
    {
        const string Rule = "@keyframes grow { from, to { width: 10px; } }";
        using var document = CreateDocument(Rule, $"width: 100px; animation: grow 4s; animation-composition: {composition}");

        Assert.Equal(expected, document.GetValue("t", "width"));
    }

    [Fact]
    public void PausedAnimationContinuesLater()
    {
        using var document = CreateDocument(Fade, "animation: fade 4s linear");

        document.MoveTo(1);
        document.Find("t").SetAttribute("style", "animation: fade 4s linear paused");
        document.Update();
        document.MoveTo(3);
        Assert.Equal("0.25", document.GetValue("t", "opacity"));
        document.Find("t").SetAttribute("style", "animation: fade 4s linear");
        document.Update();
        document.MoveTo(4);
        Assert.Equal("0.5", document.GetValue("t", "opacity"));
    }

    [Fact]
    public void OtherRuleAppliesToRunningAnimation()
    {
        using var document = CreateDocument("@keyframes grow { to { width: 400px; } }", "width: 0px; animation: grow 4s linear");

        document.MoveTo(1);
        Assert.Equal("100px", document.GetValue("t", "width"));
        document.Find("t").SetAttribute("style", "width: 40px; animation: grow 8s linear");
        document.Update();

        Assert.Equal("85px", document.GetValue("t", "width"));
    }

    [Fact]
    public void ChildrenInheritCurrentValue()
    {
        const string Rule = "@keyframes color { from { color: rgb(0, 0, 0); } to { color: rgb(200, 100, 0); } }";
        using var document = CreateDocument(Rule, "animation: color 4s linear", "<b id=c>x</b>");

        document.MoveTo(2);

        Assert.Equal("rgb(100, 50, 0)", document.GetValue("c", "color"));
    }

    [Fact]
    public void ExplicitInheritanceUsesCurrentValue()
    {
        using var document = CreateDocument(Fade, "animation: fade 4s linear", "<b id=c style='opacity: inherit'>x</b>");

        document.MoveTo(1);

        Assert.Equal("0.25", document.GetValue("c", "opacity"));
    }

    [Fact]
    public void FontSizeAffectsOtherUnits()
    {
        const string Rule = "@keyframes grow { from { font-size: 10px; } to { font-size: 30px; } }";
        using var document = CreateDocument(Rule, "width: 2em; animation: grow 4s linear", "<b id=c style='width: 3em'>x</b>");

        document.MoveTo(2);

        Assert.Equal("20px", document.GetValue("t", "font-size"));
        Assert.Equal("40px", document.GetValue("t", "width"));
        Assert.Equal("60px", document.GetValue("c", "width"));
    }

    [Fact]
    public void AnimatesParts()
    {
        const string Rules = "@keyframes grow { from { width: 0px; } to { width: 40px; } } #t::before { content: 'x'; animation: grow 4s linear; }";
        using var document = CreateDocument(Rules, "");

        document.MoveTo(1);

        Assert.Equal("10px", document.FindPartValue("t", CssPseudoElement.Before, "width"));
    }

    [Theory]
    [InlineData("@property --size { syntax: '<length>'; inherits: false; initial-value: 0px; }", "15px")]
    [InlineData("", "20px")]
    public void AnimatesCustomProperty(string registration, string expected)
    {
        const string Rule = "@keyframes grow { from { --size: 10px; } to { --size: 20px; } }";
        using var document = CreateDocument(registration + Rule, "width: var(--size); animation: grow 4s linear");

        document.MoveTo(2);

        Assert.Equal(expected, document.GetValue("t", "width"));
    }

    [Fact]
    public void VariableInStepUsesValueOfElement()
    {
        using var document = CreateDocument("@keyframes grow { from, to { width: var(--size); } }", "--size: 7px; animation: grow 4s");

        Assert.Equal("7px", document.GetValue("t", "width"));
    }

    [Fact]
    public void HiddenElementStartsAgain()
    {
        using var document = CreateDocument(Fade, "animation: fade 4s linear");

        document.MoveTo(1);
        document.Find("t").SetAttribute("style", "animation: fade 4s linear; display: none");
        document.MoveTo(2);
        document.Find("t").SetAttribute("style", "animation: fade 4s linear");
        document.Update();
        Assert.Equal("0", document.GetValue("t", "opacity"));
        document.MoveTo(3);

        Assert.Equal("0.25", document.GetValue("t", "opacity"));
    }

    [Fact]
    public void ReportsNextChange()
    {
        using var document = CreateDocument(Fade, "animation: fade 4s linear 2s");

        Assert.Equal(2, document.Engine.Animations.FindNextTime());
        document.MoveTo(3);
        Assert.Equal(3, document.Engine.Animations.FindNextTime());
        document.MoveTo(7);
        Assert.Null(document.Engine.Animations.FindNextTime());
    }

    [Fact]
    public void OtherElementsKeepTheirStyles()
    {
        using var document = CreateDocument(Fade, "animation: fade 4s linear", "<b id=c>x</b>");
        var style = document.Engine.GetStyle(document.Find("c"));

        Assert.Equal(StyleChange.Paint, document.MoveTo(1));

        Assert.Same(style, document.Engine.GetStyle(document.Find("c")));
        Assert.Equal(StyleChange.None, document.Update());
    }

    // The names of anchors in a keyframe belong to the shadow tree with the rule.
    [Theory]
    [InlineData("--other")]
    [InlineData("var(--missing, --other)")]
    public void NameInKeyframeHasTree(string value)
    {
        var sheet = "@keyframes a { from { position-try-fallbacks: " + value + " } } b { animation: a 9s step-end }";
        using var document = new StyledDocument($"<div><template shadowrootmode=open><style>{sheet}</style><b></b></template></div>", playsAnimations: true);
        var root = document.Document.QuerySelector("div")!.ShadowRoot!;

        var style = document.Engine.GetStyle(root.QuerySelector("b")!).Style;

        Assert.Equal("--other", style.GetResolvedValue(CssPropertyId.PositionTryFallbacks).ToString());
        Assert.Equal(root, style.AnchorTrees.Fallbacks);
    }

    // The name belongs to the style sheet around the shadow tree, and not to the one inside of it.
    [Fact]
    public void FindsRuleInTreeOfStyleSheet()
    {
        const string Markup = """
            <style>@keyframes grow { from, to { width: 1px; } } div::part(inner) { animation: grow 4s; }</style>
            <div><template shadowrootmode=open><style>@keyframes grow { from, to { width: 2px; } } b { animation: grow 4s; }</style><i part=inner></i><b></b></template></div>
            """;
        using var document = new StyledDocument(Markup, playsAnimations: true);
        var root = document.Document.QuerySelector("div")!.ShadowRoot!;

        Assert.Equal("1px", FindWidth("i"));
        Assert.Equal("2px", FindWidth("b"));

        string FindWidth(string selector)
        {
            return document.Engine.GetStyle(root.QuerySelector(selector)!).Style.GetResolvedValue(CssPropertyId.Width).ToString();
        }
    }

    [Fact]
    public void WithoutClockFiniteAnimationsAreFinished()
    {
        const string Style = "opacity: 0.1; animation: fade 4s linear 2s";
        using var finished = new StyledDocument($"<style>{Fade}</style><p id=t style='{Style} forwards'>x");
        using var endless = new StyledDocument($"<style>{Fade}</style><p id=t style='{Style} infinite both'>x");

        Assert.Equal("1", finished.GetValue("t", "opacity"));
        Assert.Equal("0.1", endless.GetValue("t", "opacity"));
    }

    [Fact]
    public void HostLimitsRepetitions()
    {
        using var document = CreateDocument(Fade, "opacity: 0.1; animation: fade 4s linear infinite");

        document.Engine.ChangeClock(() => 9, 2);
        document.Update();

        Assert.Equal("0.1", document.GetValue("t", "opacity"));
    }

    [Fact]
    public void LimitsNumberOfAnimatedElements()
    {
        const string Style = "animation: fade 4s linear forwards";
        var options = new StyleOptions(maximumAnimatedElementCount: 1);
        using var document = new StyledDocument(
            $"<style>{Fade}</style><p id=t style='{Style}'>x<p id=u style='{Style}'>y",
            options,
            new StyleEnvironment(),
            true);

        // The order of the elements does not matter.
        string[] values = [document.GetValue("t", "opacity"), document.GetValue("u", "opacity")];
        Assert.Contains("0", values);
        Assert.Contains("1", values);
    }

    private static StyledDocument CreateDocument(string rules, string style, string content = "x")
    {
        return new StyledDocument($"<style>{rules}</style><div id=t style=\"{style}\">{content}</div>", playsAnimations: true);
    }
}
