using HyperText.Css.Selectors;
using HyperText.Style.Selectors;
using Xunit;

namespace HyperText.Style.Tests;

// The styles of scroll buttons, scroll marks and their groups
public sealed class ScrollControlTests
{
    private const string Page = "<div id=s style='scroll-marker-group: after; overflow: auto'><p id=a></p><p id=b></p></div>";

    // The argument of the button can be a direction on the screen or in the text.
    [Theory]
    [InlineData("up", "", CssPseudoElement.ScrollButtonBlockStart)]
    [InlineData("down", "", CssPseudoElement.ScrollButtonBlockEnd)]
    [InlineData("left", "", CssPseudoElement.ScrollButtonInlineStart)]
    [InlineData("right", "", CssPseudoElement.ScrollButtonInlineEnd)]
    [InlineData("right", "direction: rtl", CssPseudoElement.ScrollButtonInlineStart)]
    [InlineData("right", "writing-mode: vertical-rl", CssPseudoElement.ScrollButtonBlockStart)]
    [InlineData("block-end", "writing-mode: vertical-rl", CssPseudoElement.ScrollButtonBlockEnd)]
    [InlineData("inline-start", "direction: rtl", CssPseudoElement.ScrollButtonInlineStart)]
    internal void RuleAppliesToOneButton(string argument, string style, CssPseudoElement expected)
    {
        using var document = new StyledDocument($"<style>#s::scroll-button({argument}) {{ content: 'x' }}</style><div id=s style='overflow: auto; {style}'></div>");
        foreach (var button in ScrollControl.Buttons)
        {
            Assert.Equal(button == expected, document.FindPartValue("s", button, "content") == "\"x\"");
        }
    }

    // Only elements with a rule have such parts, and only a box that can scroll has buttons.
    [Fact]
    public void PartsNeedRules()
    {
        using var document = new StyledDocument("<style>#a::scroll-marker { content: '' } #t::scroll-button(*) { content: '' }</style>" + Page + "<div id=t></div>");
        Assert.NotNull(document.FindPartValue("a", CssPseudoElement.ScrollMarker, "content"));
        Assert.Null(document.FindPartValue("b", CssPseudoElement.ScrollMarker, "content"));
        Assert.Null(document.FindPartValue("s", CssPseudoElement.ScrollButtonBlockEnd, "content"));
    }

    // The mark inherits from its own element, but the group decides about its layout. By default,
    // marks look like links.
    [Theory]
    [InlineData("block", "inline")]
    [InlineData("flex", "block")]
    public void MarkInheritsFromElement(string groupDisplay, string expectedDisplay)
    {
        var markup = $"<style>#s::scroll-marker-group {{ display: {groupDisplay}; letter-spacing: 1px }} p {{ letter-spacing: 2px }} p::scroll-marker {{ content: '' }}</style>";
        using var document = new StyledDocument(markup + Page);
        Assert.Equal("2px", document.FindPartValue("a", CssPseudoElement.ScrollMarker, "letter-spacing"));
        Assert.Equal("rgb(0, 0, 238)", document.FindPartValue("a", CssPseudoElement.ScrollMarker, "color"));
        Assert.Equal(expectedDisplay, document.FindPartValue("a", CssPseudoElement.ScrollMarker, "display"));
    }

    [Theory]
    [InlineData(":target-current", PartState.Current)]
    [InlineData(":target-before", PartState.BeforeCurrent)]
    [InlineData(":target-after", PartState.AfterCurrent)]
    [InlineData(":hover", PartState.Hovered)]
    [InlineData(":active", PartState.Active)]
    internal void MarkHasStates(string selector, PartState state)
    {
        using var document = new StyledDocument($"<style>p::scroll-marker {{ content: ''; order: 1 }} p::scroll-marker{selector} {{ order: 2 }}</style>{Page}");
        var mark = ScrollControl.CreateTarget(document.Find("a"), CssPseudoElement.ScrollMarker);
        Assert.Equal("1", document.FindPartValue("a", CssPseudoElement.ScrollMarker, "order"));
        Assert.True(document.Engine.ChangePartState(mark, state, state));
        document.Update();
        Assert.Equal("2", document.FindPartValue("a", CssPseudoElement.ScrollMarker, "order"));
        Assert.Equal("1", document.FindPartValue("b", CssPseudoElement.ScrollMarker, "order"));
        Assert.True(document.Engine.ChangePartState(mark, state, PartState.None));
        document.Update();
        Assert.Equal("1", document.FindPartValue("a", CssPseudoElement.ScrollMarker, "order"));
    }

    [Fact]
    public void DisabledButtonHasOwnStyle()
    {
        using var document = new StyledDocument("<style>#s::scroll-button(*) { content: ''; order: 1 } #s::scroll-button(down):disabled { order: 2 } #s::scroll-button(*):enabled { order: 3 }</style>" + Page);
        var button = ScrollControl.CreateTarget(document.Find("s"), CssPseudoElement.ScrollButtonBlockEnd);
        Assert.Equal("3", document.FindPartValue("s", CssPseudoElement.ScrollButtonBlockEnd, "order"));
        Assert.True(document.Engine.ChangePartState(button, PartState.Disabled, PartState.Disabled));
        document.Update();
        Assert.Equal("2", document.FindPartValue("s", CssPseudoElement.ScrollButtonBlockEnd, "order"));
        Assert.Equal("3", document.FindPartValue("s", CssPseudoElement.ScrollButtonBlockStart, "order"));
    }

    // The focus of a mark also counts for its group and for the box that scrolls, but not for the
    // element that the mark stands for.
    [Fact]
    public void FocusOfMarkIsInScroller()
    {
        const string Rules = "<style>#s::scroll-marker-group:focus-within { order: 2 } p::scroll-marker { content: '' } p::scroll-marker:focus { order: 3 }"
            + " p::scroll-marker:focus-visible { flex-grow: 4 } #s:focus-within { order: 5 } p:focus-within { order: 6 }</style>";
        using var document = new StyledDocument(Rules + Page);
        var mark = ScrollControl.CreateTarget(document.Find("a"), CssPseudoElement.ScrollMarker);
        var group = ScrollControl.CreateTarget(document.Find("s"), CssPseudoElement.ScrollMarkerGroup);
        Assert.True(document.Engine.ChangePartFocus(new PartFocus(mark, group, document.Find("s"), true)));
        document.Update();
        Assert.Equal("2", document.FindPartValue("s", CssPseudoElement.ScrollMarkerGroup, "order"));
        Assert.Equal("3", document.FindPartValue("a", CssPseudoElement.ScrollMarker, "order"));
        Assert.Equal("4", document.FindPartValue("a", CssPseudoElement.ScrollMarker, "flex-grow"));
        Assert.Equal("5", document.GetValue("s", "order"));
        Assert.Equal("0", document.GetValue("a", "order"));
        Assert.True(document.Engine.ChangePartFocus(null));
        document.Update();
        Assert.Equal("0", document.GetValue("s", "order"));
        Assert.Equal("0", document.FindPartValue("a", CssPseudoElement.ScrollMarker, "order"));
    }

    // Links in a group have the same states as marks.
    [Fact]
    public void LinkCanBeCurrent()
    {
        using var document = new StyledDocument("<style>a:target-current { order: 2 }</style><nav style='scroll-target-group: auto'><a id=x href='#a'>a</a></nav>" + Page);
        Assert.Equal("0", document.GetValue("x", "order"));
        Assert.True(document.Engine.ChangePartState(new StyleTarget(document.Find("x")), PartState.Current, PartState.Current));
        document.Update();
        Assert.Equal("2", document.GetValue("x", "order"));
    }
}
