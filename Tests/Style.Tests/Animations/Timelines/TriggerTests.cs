using Xunit;

namespace HyperText.Style.Tests.Animations.Timelines;

// Animations that start and stop at certain scroll positions, with the property "animation-trigger"
public sealed class TriggerTests
{
    private const string Fade = "@keyframes fade { from { opacity: 0 } to { opacity: 1 } }";

    // The range is from 40 to 60 pixels.
    private const string Trigger = "timeline-trigger: --go scroll() 40% 60%";

    [Fact]
    public void AnimationWaitsForTrigger()
    {
        using var document = CreateDocument("opacity: 0.5; animation: fade 10s linear; animation-trigger: --go play");
        document.MoveTo(5);
        Assert.Equal("0.5", document.GetValue("t", "opacity"));
        document.Scroll("s", 50);
        Assert.Equal("0", document.GetValue("t", "opacity"));
        document.MoveTo(7);
        Assert.Equal("0.2", document.GetValue("t", "opacity"));

        // The end of the range only matters for a second action.
        document.Scroll("s", 0);
        document.MoveTo(8);
        Assert.Equal("0.3", document.GetValue("t", "opacity"));
    }

    [Theory]
    [InlineData("backwards", "0")]
    [InlineData("both", "0")]
    [InlineData("forwards", "0.5")]
    [InlineData("none", "0.5")]
    public void FillModeDecidesAboutTimeBeforeTrigger(string fillMode, string expected)
    {
        using var document = CreateDocument($"opacity: 0.5; animation: fade 10s linear {fillMode}; animation-trigger: --go play");
        document.Scroll("s", 0);

        Assert.Equal(expected, document.GetValue("t", "opacity"));
    }

    [Fact]
    public void AnimationGoesBackOutsideOfRange()
    {
        using var document = CreateDocument("animation: fade 10s linear both; animation-trigger: --go play-forwards play-backwards");
        document.Scroll("s", 50);
        document.MoveTo(4);
        Assert.Equal("0.4", document.GetValue("t", "opacity"));
        document.Scroll("s", 90);
        document.MoveTo(5);
        Assert.Equal("0.3", document.GetValue("t", "opacity"));
        document.Scroll("s", 50);
        document.MoveTo(7);
        Assert.Equal("0.5", document.GetValue("t", "opacity"));

        // A finished animation goes back from its end, even if it finished long ago.
        document.MoveTo(100);
        document.Scroll("s", 0);
        document.MoveTo(101);
        Assert.Equal("0.9", document.GetValue("t", "opacity"));
    }

    [Theory]
    [InlineData("play pause", "0.4", "0.6")]
    [InlineData("play reset", "0", "0.2")]
    [InlineData("replay none", "0.6", "0.2")]
    [InlineData("play-once none", "0.6", "0.8")]
    [InlineData("pause none", "0", "0")]
    public void ActionsControlAnimation(string actions, string outside, string insideAgain)
    {
        using var document = CreateDocument($"animation: fade 10s linear both; animation-trigger: --go {actions}");
        document.Scroll("s", 50);
        document.MoveTo(4);
        document.Scroll("s", 0);
        document.MoveTo(6);
        Assert.Equal(outside, document.GetValue("t", "opacity"));
        document.Scroll("s", 50);
        document.MoveTo(8);
        Assert.Equal(insideAgain, document.GetValue("t", "opacity"));
    }

    [Fact]
    public void AnimationPlaysOnce()
    {
        using var document = CreateDocument("animation: fade 1s linear; opacity: 0.5; animation-trigger: --go play-once");
        document.Scroll("s", 50);
        document.MoveTo(3);
        document.Scroll("s", 0);
        document.Scroll("s", 50);
        document.MoveTo(3.5);

        Assert.Equal("0.5", document.GetValue("t", "opacity"));
    }

    // The trigger only ends outside of the second range, which is larger.
    [Fact]
    public void SecondRangeKeepsTriggerActive()
    {
        using var document = CreateDocument(
            "animation: fade 10s linear both; animation-trigger: --go play-forwards play-backwards",
            "timeline-trigger: --go scroll() 40% 60% / 20% 80%");
        document.Scroll("s", 30);
        document.MoveTo(1);
        Assert.Equal("0", document.GetValue("t", "opacity"));
        document.Scroll("s", 50);
        document.MoveTo(4);
        document.Scroll("s", 70);
        document.MoveTo(5);
        Assert.Equal("0.4", document.GetValue("t", "opacity"));
        document.Scroll("s", 90);
        document.MoveTo(6);
        Assert.Equal("0.3", document.GetValue("t", "opacity"));
    }

    [Fact]
    public void ScopeSeparatesNames()
    {
        const string Style = "animation: fade 10s linear both; animation-trigger: --go play";
        using var document = new ScrolledDocument(
            $"""
            <style>{Fade}</style>
            <div id=s style='{Trigger}'></div>
            <div style='trigger-scope: --go'><div id=t style='{Style}'></div></div>
            <div id=u style='{Style}'></div>
            """);
        document.Scroll("s", 50);
        document.MoveTo(5);

        Assert.Equal("0", document.GetValue("t", "opacity"));
        Assert.Equal("0.5", document.GetValue("u", "opacity"));
    }

    [Fact]
    public void ClockTriggersAtOnce()
    {
        using var document = CreateDocument("animation: fade 10s linear; animation-trigger: --go play", "timeline-trigger: --go auto");
        document.MoveTo(0);
        document.MoveTo(5);

        Assert.Equal("0.5", document.GetValue("t", "opacity"));
    }

    // The last value of a property such as "animation-play-state: paused" is stronger than a
    // trigger.
    [Fact]
    public void PausedAnimationIgnoresTrigger()
    {
        using var document = CreateDocument("animation: fade 10s linear both paused; animation-trigger: --go play");
        document.Scroll("s", 50);
        document.MoveTo(5);

        Assert.Equal("0", document.GetValue("t", "opacity"));
    }

    private static ScrolledDocument CreateDocument(string style, string trigger = Trigger)
    {
        return new ScrolledDocument($"<style>{Fade}</style><div id=s style='{trigger}'></div><div id=t style='{style}'></div>");
    }
}
