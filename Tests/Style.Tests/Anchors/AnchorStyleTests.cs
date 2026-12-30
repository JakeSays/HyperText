using HyperText.Css;
using HyperText.Style.Anchors;
using Xunit;

namespace HyperText.Style.Tests.Anchors;

public sealed class AnchorStyleTests
{
    private const string Markup = "<div id=a></div>";

    [Fact]
    public void FunctionsGetTheirLengthsFromTheLayout()
    {
        using var document = new StyledDocument("<style>#a { top: anchor(bottom); left: calc(anchor(--x left) + 5px); width: anchor-size(height) }</style>" + Markup);
        var style = FindStyle(document, new FixedAnchors(30));
        Assert.Equal("30px", GetValue(style, "top"));
        Assert.Equal("35px", GetValue(style, "left"));
        Assert.Equal("30px", GetValue(style, "width"));
        Assert.True(style.UsesAnchors);
    }

    [Fact]
    public void MissingAnchorInvalidatesTheDeclaration()
    {
        using var document = new StyledDocument(
            "<style>#a { top: 10px; top: anchor(bottom); left: calc(anchor(left, 7px) + 1px); width: anchor-size(height) }</style>" + Markup);
        var style = FindStyle(document, new FixedAnchors(null));
        Assert.Equal("auto", GetValue(style, "top"));
        Assert.Equal("8px", GetValue(style, "left"));
        Assert.Equal("auto", GetValue(style, "width"));
    }

    [Fact]
    public void FunctionsAreInvalidWithoutALayout()
    {
        using var document = new StyledDocument("<style>#a { top: anchor(bottom); left: anchor(left, 7px) }</style>" + Markup);
        Assert.Equal("auto", document.GetValue("a", "top"));
        Assert.Equal("7px", document.GetValue("a", "left"));
    }

    [Theory]
    [InlineData("flip-block", "4px 2px 1px 3px", "bottom")]
    [InlineData("flip-inline", "1px 3px 4px 2px", "top")]
    [InlineData("flip-start", "3px 4px 2px 1px", "left")]
    public void FlipExchangesSides(string change, string insets, string area)
    {
        // The order of the property "inset" is top, right, bottom, left.
        using var document = new StyledDocument(
            $"<style>#a {{ inset: 1px 2px 4px 3px; position-area: top; position-try-fallbacks: {change} }}</style>" + Markup);
        var style = FindFirstFallback(document);
        var expected = insets.Split(' ');
        Assert.Equal(expected[0], GetValue(style, "top"));
        Assert.Equal(expected[1], GetValue(style, "right"));
        Assert.Equal(expected[2], GetValue(style, "bottom"));
        Assert.Equal(expected[3], GetValue(style, "left"));
        Assert.Equal(area, GetValue(style, "position-area"));
    }

    [Fact]
    public void FlipExchangesSizesAndAlignments()
    {
        using var document = new StyledDocument(
            "<style>#a { width: 10px; max-height: 20px; margin: 1px 2px 3px 4px; align-self: end; position-try-fallbacks: flip-start }</style>" + Markup);
        var style = FindFirstFallback(document);
        Assert.Equal("auto", GetValue(style, "width"));
        Assert.Equal("10px", GetValue(style, "height"));
        Assert.Equal("20px", GetValue(style, "max-width"));
        Assert.Equal("4px", GetValue(style, "margin-top"));
        Assert.Equal("1px", GetValue(style, "margin-left"));
        Assert.Equal("end", GetValue(style, "justify-self"));
        Assert.Equal("auto", GetValue(style, "align-self"));
    }

    [Fact]
    public void RuleReplacesDeclarations()
    {
        const string StyleSheet = """
            #a { top: 1px; left: 2px; width: 3px !important; position-try-fallbacks: --p }
            @position-try --p { top: 10px; width: 30px; margin: 5px }
            """;
        using var document = new StyledDocument($"<style>{StyleSheet}</style>" + Markup);
        var style = FindFirstFallback(document);
        Assert.Equal("10px", GetValue(style, "top"));
        Assert.Equal("2px", GetValue(style, "left"));
        Assert.Equal("3px", GetValue(style, "width"));
        Assert.Equal("5px", GetValue(style, "margin-right"));
    }

    [Fact]
    public void RuleCanBeMissing()
    {
        using var document = new StyledDocument("<style>#a { position-try-fallbacks: --missing }</style>" + Markup);
        var element = document.Find("a");
        var fallback = Assert.Single(PositionFallback.Create(document.Engine.GetStyle(element).Style));
        Assert.Null(document.Engine.FindPositionStyle(element, null, new FixedAnchors(null), fallback));
    }

    [Fact]
    public void ChildrenInheritThePosition()
    {
        using var document = new StyledDocument("<style>#a { top: anchor(bottom) } #b { top: inherit }</style><div id=a><p id=b></p></div>");
        Assert.Equal("auto", document.GetValue("b", "top"));
        var style = FindStyle(document, new FixedAnchors(30));
        Assert.True(document.Engine.ChangePosition(document.Find("a"), style));
        document.Update();
        Assert.Equal("30px", document.GetValue("b", "top"));

        // An equal style does not change anything.
        Assert.False(document.Engine.ChangePosition(document.Find("a"), FindStyle(document, new FixedAnchors(30))));
    }

    private static ComputedStyle FindStyle(StyledDocument document, AnchorSource anchors)
    {
        return document.Engine.FindPositionStyle(document.Find("a"), null, anchors, null)!;
    }

    private static ComputedStyle FindFirstFallback(StyledDocument document)
    {
        var element = document.Find("a");
        var fallback = PositionFallback.Create(document.Engine.GetStyle(element).Style)[0];
        return document.Engine.FindPositionStyle(element, null, new FixedAnchors(null), fallback)!;
    }

    private static string GetValue(ComputedStyle style, string property)
    {
        return style.GetResolvedValue(CssProperties.Find(property)!.Value).ToString();
    }
}
