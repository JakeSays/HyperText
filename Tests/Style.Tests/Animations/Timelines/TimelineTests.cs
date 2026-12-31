using HyperText.Css.Selectors;
using HyperText.Style.Animations.Timelines;
using Xunit;

namespace HyperText.Style.Tests.Animations.Timelines;

// Animations that depend on the scroll position
public sealed class TimelineTests
{
    private const string Fade = "@keyframes fade { from { opacity: 0 } to { opacity: 1 } }";

    [Fact]
    public void ScrollPositionMovesAnimation()
    {
        using var document = CreateDocument("animation: fade linear; animation-timeline: scroll()");

        document.Scroll("t", 0);
        Assert.Equal("0", document.GetValue("t", "opacity"));
        document.Scroll("t", 25);
        Assert.Equal("0.25", document.GetValue("t", "opacity"));

        // The clock does not have any influence.
        document.MoveTo(1000);
        Assert.Equal("0.25", document.GetValue("t", "opacity"));
        Assert.Equal(["Nearest t Block"], document.Requests);
    }

    // The user cannot scroll any further than to the end, so the last value has to be visible
    // there.
    [Fact]
    public void LastPositionBelongsToAnimation()
    {
        using var document = CreateDocument("opacity: 0.5; animation: fade linear; animation-timeline: scroll()");
        document.Scroll("t", 100);
        Assert.Equal("1", document.GetValue("t", "opacity"));

        document.SetStyle("t", "opacity: 0.5; animation: fade linear; animation-timeline: scroll(); animation-range: 0% 50%");
        Assert.Equal("0.5", document.GetValue("t", "opacity"));
    }

    [Fact]
    public void ContentWithoutOverflowDoesNotHaveEffect()
    {
        using var document = CreateDocument("opacity: 0.5; animation: fade linear both; animation-timeline: scroll()");
        document.Scroll("t", new TimelineState(0, 0, 0, 0));

        Assert.Equal("0.5", document.GetValue("t", "opacity"));
    }

    [Theory]
    [InlineData("animation-timeline: none")]
    [InlineData("animation-timeline: --unknown")]
    public void MissingTimelineStaysAtStart(string style)
    {
        using var document = CreateDocument($"opacity: 0.5; animation: fade 1s linear; {style}");
        document.MoveTo(5);

        Assert.Equal("0", document.GetValue("t", "opacity"));
    }

    // Times are only shares of the timeline.
    [Theory]
    [InlineData("animation-duration: 3s; animation-delay: 1s", "0.333333")]
    [InlineData("animation-duration: 1s; animation-iteration-count: 2", "1")]
    [InlineData("animation-iteration-count: 4", "0")]
    [InlineData("animation-direction: reverse", "0.5")]
    [InlineData("animation-range: 25% 100%", "0.333333")]
    [InlineData("animation-range: 60% 100%; animation-fill-mode: both", "0")]
    [InlineData("animation-range: 0px 80px", "0.625")]
    [InlineData("animation-duration: 0s; animation-fill-mode: both", "1")]
    public void TimesAreSharesOfTimeline(string style, string expected)
    {
        using var document = CreateDocument($"animation: fade linear; animation-timeline: scroll(); {style}");
        var position = style.Contains("iteration-count: 2", System.StringComparison.Ordinal)
            ? 49.9999999
            : 50;
        document.Scroll("t", position);

        Assert.Equal(expected, document.GetValue("t", "opacity"));
    }

    [Fact]
    public void StepsCanBeAtPlacesOfElement()
    {
        const string Style = "@keyframes show { entry 0% { opacity: 0 } entry 100% { opacity: 1 } exit 0% { opacity: 0.8 } exit 100% { opacity: 0 } }";
        using var document = new ScrolledDocument($"<style>{Style}</style><div id=t style='animation: show linear both; animation-timeline: view()'></div>");

        document.Scroll("t", CreateView(250));
        Assert.Equal("0.5", document.GetValue("t", "opacity"));
        document.Scroll("t", CreateView(400));
        Assert.Equal("0.9", document.GetValue("t", "opacity"));
        document.Scroll("t", CreateView(550));
        Assert.Equal("0.4", document.GetValue("t", "opacity"));

        // The clock does not have such places.
        document.SetStyle("t", "animation: show 10s linear both");
        Assert.Equal("1", document.GetValue("t", "opacity"));
    }

    [Fact]
    public void NameBelongsToClosestElement()
    {
        using var document = new ScrolledDocument(
            $$"""
            <style>{{Fade}} .s { scroll-timeline: --t inline }</style>
            <div id=outer class=s><div id=inner class=s><div id=t style='animation: fade linear; animation-timeline: --t'></div></div></div>
            """);
        document.Scroll("outer", 10);
        document.Scroll("inner", 30);

        Assert.Equal(["Self inner Inline"], document.Requests);
        Assert.Equal("0.3", document.GetValue("t", "opacity"));
        document.SetStyle("inner", "scroll-timeline-name: none");
        Assert.Equal("0.1", document.GetValue("t", "opacity"));
    }

    // An element cannot see the names of its neighbors, unless an element around both allows it.
    [Fact]
    public void ScopeMakesNameVisible()
    {
        using var document = new ScrolledDocument(
            $"""
            <style>{Fade}</style>
            <div id=scope><div id=t style='animation: fade linear; animation-timeline: --t'></div><p id=a style='view-timeline: --t x'></p><p id=b></p></div>
            """);
        document.Scroll("a", 40);
        Assert.Empty(document.Requests);
        document.SetStyle("scope", "timeline-scope: --t");
        Assert.Equal("0.4", document.GetValue("t", "opacity"));
        Assert.Equal(["View a X"], document.Requests);

        // With two of them, nobody knows which one is right.
        document.SetStyle("b", "view-timeline: --t");
        Assert.Equal("1", document.GetValue("t", "opacity"));
        Assert.Empty(document.Requests);
    }

    [Fact]
    public void PausedAnimationKeepsPlace()
    {
        const string Style = "animation: fade linear; animation-timeline: scroll()";
        using var document = CreateDocument(Style);
        document.Scroll("t", 20);
        document.SetStyle("t", $"{Style}; animation-play-state: paused");
        document.Scroll("t", 70);
        Assert.Equal("0.2", document.GetValue("t", "opacity"));
        document.SetStyle("t", Style);
        Assert.Equal("0.7", document.GetValue("t", "opacity"));
    }

    // An animation that is paused from the start still has a place.
    [Fact]
    public void PausedAnimationWithCalculationStartsAtPosition()
    {
        const string Style = "animation: fade linear paused; animation-timeline: view(calc(10px + 5%) 2em)";
        using var document = CreateDocument(Style);
        document.Scroll("t", 20);
        document.Scroll("t", 70);
        Assert.Equal("0.2", document.GetValue("t", "opacity"));

        // The same style again does not change the timeline.
        document.SetStyle("t", $"{Style}; color: red");
        Assert.Equal("0.2", document.GetValue("t", "opacity"));
    }

    [Fact]
    public void ClockContinuesAtPlaceOfTimeline()
    {
        using var document = CreateDocument("animation: fade 10s linear; animation-timeline: scroll()");
        document.Scroll("t", 60);
        document.SetStyle("t", "animation: fade 10s linear");
        Assert.Equal("0.6", document.GetValue("t", "opacity"));
        document.MoveTo(2);
        Assert.Equal("0.8", document.GetValue("t", "opacity"));
    }

    [Fact]
    public void PartHasOwnTimeline()
    {
        using var document = new ScrolledDocument(
            $$"""<style>{{Fade}} #t::before { content: 'x'; animation: fade linear; animation-timeline: view() }</style><div id=t></div>""");
        document.Scroll("t", 30);

        Assert.Equal("0.3", document.FindPartValue("t", CssPseudoElement.Before, "opacity"));
        Assert.Equal("1", document.GetValue("t", "opacity"));
    }

    // An element with 100 pixels in a window with 300 pixels
    private static TimelineState CreateView(double position)
    {
        return new TimelineState(position, 1000, 200, 600, 100, 100);
    }

    private static ScrolledDocument CreateDocument(string style)
    {
        return new ScrolledDocument($"<style>{Fade}</style><div id=t style='{style}'></div>");
    }
}
