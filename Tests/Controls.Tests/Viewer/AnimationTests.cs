using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using HyperText.Painting.Tests.Images;
using Xunit;

namespace HyperText.Controls.Tests.Viewer;

public sealed class AnimationTests
{
    private const int FrameTime = 30;
    private const int Size = 40;

    // A point inside of the image
    private const int X = 10;
    private const int Y = 10;

    private static readonly Color Red = Color.FromRgb(0xFF, 0, 0);
    private static readonly Color Blue = Color.FromRgb(0, 0, 0xFF);
    private static readonly string Address = CreateAddress(0);
    private static readonly string Image = $"<img src='{Address}' style='display: block'>";

    [Fact]
    public Task ImagePlays()
    {
        return ViewerWindow.Run(Image, static async window =>
        {
            for (var i = 0; i < 3; i++)
            {
                await WaitFor(window, Red);
                await WaitFor(window, Blue);
            }
        });
    }

    [Fact]
    public Task BackgroundPlays()
    {
        return ViewerWindow.Run($"<div style='height: 200px; background: url({Address})'>text</div>", static async window =>
        {
            await WaitFor(window, Blue);
            await WaitFor(window, Red);
            await WaitFor(window, Blue);
        });
    }

    [Fact]
    public Task ClickStopsImage()
    {
        return ViewerWindow.Run(Image, static async window =>
        {
            await WaitFor(window, Blue);
            window.Click(X, Y);
            Assert.Single(await CollectColors(window));
            window.Click(X, Y);
            await WaitFor(window, Red);
            await WaitFor(window, Blue);
        });
    }

    [Fact]
    public Task ClickOnLinkOnlyOpensIt()
    {
        return ViewerWindow.Run($"<a href='https://a.example/'>{Image}</a>", static async window =>
        {
            var addresses = new List<string>();
            window.Viewer.LinkActivated += (_, e) => addresses.Add(e.Address);
            await WaitFor(window, Blue);
            window.Click(X, Y);
            Assert.Equal(["https://a.example/"], addresses);
            await WaitFor(window, Red);
            await WaitFor(window, Blue);
        });
    }

    // This also works while a part of the message is selected, and the selection stays.
    [Fact]
    public Task ShiftClickStopsImageInLink()
    {
        return ViewerWindow.Run($"<a href='https://a.example/'>{Image}</a><p>text</p>", static async window =>
        {
            var addresses = new List<string>();
            window.Viewer.LinkActivated += (_, e) => addresses.Add(e.Address);
            await WaitFor(window, Blue);
            window.Click(X, Y, 1, KeyModifiers.Shift);
            Assert.Single(await CollectColors(window));
            Assert.False(window.Viewer.HasSelection);
            window.Click(X, Y, 1, KeyModifiers.Shift);
            await WaitFor(window, Red);
            await WaitFor(window, Blue);

            window.Click(5, Size + 25, 2);
            Assert.Equal("text", window.Viewer.SelectedText);
            window.Click(X, Y, 1, KeyModifiers.Shift);
            Assert.Single(await CollectColors(window));
            Assert.Equal("text", window.Viewer.SelectedText);
            Assert.Empty(addresses);
        });
    }

    [Fact]
    public Task HostCanSwitchAnimationsOff()
    {
        return ViewerWindow.Run(Image, static async window =>
        {
            await WaitFor(window, Blue);
            window.Viewer.PlayAnimations = false;
            Assert.Equal([Red], await CollectColors(window));

            // The user can still play a single image, until the host changes the setting again.
            window.Click(X, Y);
            await WaitFor(window, Blue);
            window.Viewer.PlayAnimations = true;
            window.Viewer.PlayAnimations = false;
            Assert.Equal([Red], await CollectColors(window));
        });
    }

    [Fact]
    public Task HostDecidesAboutLoops()
    {
        return ViewerWindow.Run("", static async window =>
        {
            window.Viewer.AnimationLoopCount = 2;
            await window.Viewer.Load(Image);
            await WaitFor(window, Red);
            await WaitFor(window, Blue);
            await WaitFor(window, Red);
            await WaitFor(window, Blue);
            Assert.Equal([Blue], await CollectColors(window));

            // The number in the file applies again if the setting is null, and this file never ends.
            window.Viewer.AnimationLoopCount = null;
            await WaitFor(window, Red);
            Assert.Throws<ArgumentException>(() => window.Viewer.AnimationLoopCount = 0);
        });
    }

    [Fact]
    public Task FileDecidesAboutLoops()
    {
        return ViewerWindow.Run($"<img src='{CreateAddress(null)}' style='display: block'>", static async window =>
        {
            await WaitFor(window, Blue);
            Assert.Equal([Blue], await CollectColors(window));
        });
    }

    // An SVG file can contain animations of a style sheet, and images that move.
    [Theory]
    [InlineData("<style>rect { animation: a 100ms step-end infinite } @keyframes a { 0% { fill: red } 50% { fill: blue } }</style><rect width='40' height='40'/>")]
    [InlineData("<image href='{0}' width='40' height='40'/>")]
    public Task ClickStopsDrawing(string content)
    {
        var file = $"<svg xmlns='http://www.w3.org/2000/svg' width='{Size}' height='{Size}'>{content.Replace("{0}", Address, StringComparison.Ordinal)}</svg>";
        var image = $"<img src='data:image/svg+xml;base64,{Convert.ToBase64String(Encoding.UTF8.GetBytes(file))}' style='display: block'>";
        return ViewerWindow.Run(image, static async window =>
        {
            await WaitFor(window, Red);
            await WaitFor(window, Blue);
            window.Click(X, Y);
            Assert.Single(await CollectColors(window));
            window.Click(X, Y);
            await WaitFor(window, Red);
            await WaitFor(window, Blue);
        });
    }

    // An image outside of the visible part does not play, and starts when the user scrolls to it.
    [Fact]
    public Task ScrollingStartsImage()
    {
        const int Distance = 1000;
        return ViewerWindow.Run($"<div style='height: {Distance}px'></div>{Image}<div style='height: {Distance}px'></div>", static async window =>
        {
            await CollectColors(window);
            window.Scroller.Offset = new Vector(0, Distance);
            await WaitFor(window, Red, Distance);
            await WaitFor(window, Blue, Distance);
            window.Scroller.Offset = default;
            await CollectColors(window);
            window.Scroller.Offset = new Vector(0, Distance);
            await WaitFor(window, Red, Distance);
            await WaitFor(window, Blue, Distance);
        });
    }

    private static string CreateAddress(int? repetitions)
    {
        var file = new GifBuilder(Size, Size, repetitions).Add(1, FrameTime).Add(3, FrameTime).Build();
        return $"data:image/gif;base64,{Convert.ToBase64String(file)}";
    }

    private static async Task WaitFor(ViewerWindow window, Color color, int top = 0)
    {
        const int MaximumSeconds = 10;
        var clock = Stopwatch.StartNew();
        while (window.FindPixel(X, top + Y) != color)
        {
            Assert.True(clock.Elapsed.TotalSeconds < MaximumSeconds, $"The image never becomes {color}.");
            await Task.Delay(1, TestContext.Current.CancellationToken);
        }
    }

    // The colors of the image during the next frames
    private static async Task<HashSet<Color>> CollectColors(ViewerWindow window)
    {
        const int FrameCount = 6;
        var colors = new HashSet<Color>();
        var clock = Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < FrameCount * FrameTime)
        {
            colors.Add(window.FindPixel(X, Y));
            await Task.Delay(1, TestContext.Current.CancellationToken);
        }

        return colors;
    }
}
