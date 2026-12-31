using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Media;
using Xunit;

namespace HyperText.Controls.Tests.Viewer;

// Animations and transitions of style sheets
public sealed class StyleAnimationTests
{
    // A point inside of the element
    private const int X = 10;
    private const int Y = 10;

    private const string Blink = """
        <style>
        @keyframes blink { 50% { background: rgb(0, 0, 255); } }
        #box { height: 40px; background: rgb(255, 0, 0); animation: blink 60ms steps(1) infinite; }
        </style>
        <body style='margin: 0'><div id=box></div>
        """;

    private static readonly Color Red = Color.FromRgb(0xFF, 0, 0);
    private static readonly Color Blue = Color.FromRgb(0, 0, 0xFF);

    [Fact]
    public Task AnimationPlays()
    {
        return ViewerWindow.Run(Blink, static async window =>
        {
            for (var i = 0; i < 3; i++)
            {
                await WaitFor(window, Red);
                await WaitFor(window, Blue);
            }
        });
    }

    // The control can be hidden while the application loads something else.
    [Fact]
    public Task StartsWhenMessageIsVisible()
    {
        const string Markup = """
            <style>@keyframes appear { from { background: rgb(255, 0, 0); } to { background: rgb(0, 0, 255); } }</style>
            <body style='margin: 0'><div style='height: 40px; animation: appear 700ms steps(1) forwards'></div>
            """;
        return ViewerWindow.Run("", static async window =>
        {
            window.Viewer.IsVisible = false;
            await window.Viewer.Load(Markup);
            await Task.Delay(800, TestContext.Current.CancellationToken);
            window.Viewer.IsVisible = true;
            Assert.Equal(Red, window.FindPixel(X, Y));
            await WaitFor(window, Blue);
        });
    }

    [Fact]
    public Task HostCanSwitchAnimationsOff()
    {
        return ViewerWindow.Run(Blink, static async window =>
        {
            await WaitFor(window, Blue);
            window.Viewer.PlayAnimations = false;
            Assert.Equal([Red], await CollectColors(window));
            window.Viewer.PlayAnimations = true;
            await WaitFor(window, Blue);
        });
    }

    [Fact]
    public Task HostLimitsRepetitions()
    {
        return ViewerWindow.Run("", static async window =>
        {
            // The computer can be busy, so the blue part has to be long enough.
            window.Viewer.AnimationLoopCount = 1;
            await window.Viewer.Load(Blink.Replace("60ms", "1s"));
            await WaitFor(window, Blue);
            await WaitFor(window, Red);
            Assert.Equal([Red], await CollectColors(window));
        });
    }

    // A style sheet can contain rules for users who prefer fewer movements.
    [Fact]
    public Task SettingReachesMediaQuery()
    {
        const string Markup = """
            <style>div { height: 40px; background: rgb(255, 0, 0); } @media (prefers-reduced-motion) { div { background: rgb(0, 0, 255); } }</style>
            <body style='margin: 0'><div></div>
            """;
        return ViewerWindow.Run(Markup, static window =>
        {
            Assert.Equal(Red, window.FindPixel(X, Y));
            window.Viewer.PlayAnimations = false;
            Assert.Equal(Blue, window.FindPixel(X, Y));
        });
    }

    // The computer can be busy, so the transition is much longer than the test.
    [Fact]
    public Task HoveringStartsTransition()
    {
        return ViewerWindow.Run(CreateTransition("60s"), static async window =>
        {
            const int MaximumSeconds = 10;
            Assert.Equal(Red, window.FindPixel(X, Y));
            window.MoveMouse(X, Y);
            var clock = Stopwatch.StartNew();
            var color = window.FindPixel(X, Y);
            while (color == Red)
            {
                Assert.True(clock.Elapsed.TotalSeconds < MaximumSeconds, "The color never changes.");
                await Task.Delay(1, TestContext.Current.CancellationToken);
                color = window.FindPixel(X, Y);
            }

            Assert.True(color != Blue, "The color changes at once.");
        });
    }

    [Fact]
    public Task TransitionEnds()
    {
        return ViewerWindow.Run(CreateTransition("200ms"), static async window =>
        {
            window.MoveMouse(X, Y);
            await WaitFor(window, Blue);
        });
    }

    // Nothing in the application should run while a message is still.
    [Fact]
    public Task FinishedAnimationDoesNotNeedFrames()
    {
        const string Markup = """
            <style>@keyframes appear { from { opacity: 0; } }</style>
            <body style='margin: 0'><div style='height: 40px; background: rgb(0, 0, 255); animation: appear 50ms'></div>
            """;
        return ViewerWindow.Run(Markup, static async window =>
        {
            await WaitFor(window, Blue);
            var updateCount = 0;
            window.Viewer.LayoutUpdated += (_, _) => updateCount++;
            await CollectColors(window);

            Assert.True(updateCount <= 1, $"There were {updateCount} layouts.");
        });
    }

    // An element that becomes blue below the mouse
    private static string CreateTransition(string duration)
    {
        return $$"""
            <style>
            div { height: 40px; background: rgb(255, 0, 0); transition: background-color {{duration}} linear; }
            div:hover { background: rgb(0, 0, 255); }
            </style>
            <body style='margin: 0'><div></div>
            """;
    }

    private static async Task WaitFor(ViewerWindow window, Color color)
    {
        const int MaximumSeconds = 10;
        var clock = Stopwatch.StartNew();
        while (window.FindPixel(X, Y) != color)
        {
            Assert.True(clock.Elapsed.TotalSeconds < MaximumSeconds, $"The element never becomes {color}.");
            await Task.Delay(1, TestContext.Current.CancellationToken);
        }
    }

    // The colors of the element during the next moments
    private static async Task<HashSet<Color>> CollectColors(ViewerWindow window)
    {
        const int Milliseconds = 200;
        var colors = new HashSet<Color>();
        var clock = Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < Milliseconds)
        {
            colors.Add(window.FindPixel(X, Y));
            await Task.Delay(1, TestContext.Current.CancellationToken);
        }

        return colors;
    }
}
