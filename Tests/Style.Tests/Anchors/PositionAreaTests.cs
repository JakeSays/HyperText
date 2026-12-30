using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Values;
using HyperText.Style.Anchors;
using Xunit;

namespace HyperText.Style.Tests.Anchors;

public sealed class PositionAreaTests
{
    private static readonly CssWritingDirection LeftToRight = new(CssValueKeyword.HorizontalTb, false);
    private static readonly CssWritingDirection RightToLeft = new(CssValueKeyword.HorizontalTb, true);
    private static readonly CssWritingDirection Vertical = new(CssValueKeyword.VerticalRl, false);

    [Theory]
    [InlineData("top", AreaSpan.Start, AreaSpan.All)]
    [InlineData("left", AreaSpan.All, AreaSpan.Start)]
    [InlineData("center", AreaSpan.Center, AreaSpan.Center)]
    [InlineData("start", AreaSpan.Start, AreaSpan.Start)]
    [InlineData("right bottom", AreaSpan.End, AreaSpan.End)]
    [InlineData("center left", AreaSpan.Center, AreaSpan.Start)]
    [InlineData("span-left bottom", AreaSpan.End, AreaSpan.StartToCenter)]
    [InlineData("start end", AreaSpan.Start, AreaSpan.End)]
    [InlineData("span-all", AreaSpan.All, AreaSpan.All)]
    [InlineData("inline-end span-block-start", AreaSpan.StartToCenter, AreaSpan.End)]
    [InlineData("y-start span-x-end", AreaSpan.Start, AreaSpan.CenterToEnd)]
    internal void WordsSelectRowsAndColumns(string value, AreaSpan vertical, AreaSpan horizontal)
    {
        var area = PositionArea.Create(Read(value), LeftToRight, LeftToRight);
        Assert.Equal(vertical, area.Vertical);
        Assert.Equal(horizontal, area.Horizontal);
    }

    [Fact]
    public void StartDependsOnTheContainer()
    {
        var area = PositionArea.Create(Read("start"), RightToLeft, LeftToRight);
        Assert.Equal(AreaSpan.Start, area.Vertical);
        Assert.Equal(AreaSpan.End, area.Horizontal);
        area = PositionArea.Create(Read("block-start inline-end"), Vertical, LeftToRight);
        Assert.Equal(AreaSpan.End, area.Vertical);
        Assert.Equal(AreaSpan.End, area.Horizontal);
    }

    [Fact]
    public void OwnStartDependsOnTheBox()
    {
        var area = PositionArea.Create(Read("self-start"), LeftToRight, RightToLeft);
        Assert.Equal(AreaSpan.Start, area.Vertical);
        Assert.Equal(AreaSpan.End, area.Horizontal);

        // The first word is for the direction across the lines of the box.
        area = PositionArea.Create(Read("self-start self-end"), LeftToRight, Vertical);
        Assert.Equal(AreaSpan.End, area.Vertical);
        Assert.Equal(AreaSpan.End, area.Horizontal);
    }

    [Theory]
    [InlineData("top", "top", true)]
    [InlineData("top left", "top", true)]
    [InlineData("top left", "top any", true)]
    [InlineData("top left", "any left", true)]
    [InlineData("top left", "any right", false)]
    [InlineData("top left", "any", true)]
    [InlineData("top left", "top span-all", false)]
    [InlineData("top", "top span-all", true)]
    [InlineData("top left", "block-start inline-start", true)]
    [InlineData("start", "top left", true)]
    [InlineData("top", "bottom", false)]
    public void ConditionsCanLeaveOutADirection(string value, string condition, bool isMatch)
    {
        var area = PositionArea.Create(Read(value), LeftToRight, LeftToRight);
        Assert.Equal(isMatch, area.Matches(Read(condition), LeftToRight, LeftToRight));
    }

    private static CssValue Read(string text)
    {
        var words = text.Split(' ');
        var first = CssKeywordValue.Create(CssValueKeywords.Find(words[0])!.Value);
        return words.Length == 1
            ? first
            : new CssPairValue(first, CssKeywordValue.Create(CssValueKeywords.Find(words[1])!.Value));
    }
}
