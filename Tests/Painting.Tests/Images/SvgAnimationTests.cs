using System;
using System.Diagnostics;
using System.Linq;
using System.Text;
using HyperText.Painting.Images;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Images;

// SVG files that move because of their style sheets, or because of the images in them
public sealed class SvgAnimationTests
{
    // The drawing is blue for one second, red for another one, and then this starts again.
    private const string Animation = "rect { fill: lime; animation: a 2s step-end infinite } @keyframes a { 0% { fill: blue } 50% { fill: red } }";
    private const string Drawing = "<rect width=\"40\" height=\"10\"/>";

    [Theory]
    [InlineData("<img src='{0}' style='display: block'>")]
    [InlineData("<object data='{0}' style='display: block'></object>")]
    [InlineData("<div style='width: 40px; height: 10px; background: url({0})'></div>")]
    [InlineData("<svg style='display: block' width=40 height=10><image href='{0}'/></svg>")]
    public void StyleSheetMovesDrawing(string markup)
    {
        using var page = CreatePage(markup, Animation);
        Assert.Equal("bb", page.DescribeRow(0, 2));
        foreach (var (time, color) in (((double, string)[])[(0, "bb"), (0.9, "bb"), (1.1, "rr"), (1.9, "rr"), (2.1, "bb"), (3.1, "rr")]))
        {
            Update(page, time);
            Assert.Equal(color, page.DescribeRow(0, 2));
        }
    }

    // The file waits for the next change, and not longer or shorter.
    [Fact]
    public void UpdateFollowsKeyframes()
    {
        using var page = CreatePage("<img src='{0}'>", "rect { animation: a 1s 5s step-end both } @keyframes a { from { fill: blue } to { fill: red } }");
        Update(page, 0);
        Assert.Equal(TimeSpan.FromSeconds(5), FindAnimation(page).NextUpdate);
        Update(page, 7);
        Assert.Equal("r", page.DescribeRow(0, 1));
        Update(page, 8);
        Assert.Null(FindAnimation(page).NextUpdate);
        Assert.False(FindAnimation(page).IsPlaying(true, null));
    }

    // The time of the file stands still while the user sees another part of the message.
    [Fact]
    public void InvisibleDrawingWaits()
    {
        const int Distance = 1000;
        using var page = CreatePage($"<img src='{{0}}' style='display: block'><p style='height: {2 * Distance}px'></p>", Animation);
        Update(page, 0);
        Update(page, 0.5);
        page.ScrollWindow(0, Distance);
        Update(page, 0.6);
        Update(page, 0.7);
        Assert.Null(FindAnimation(page).NextUpdate);
        Update(page, 100);
        var count = 0;
        page.Images.AnimationAppeared += () => count++;
        page.ScrollWindow(0, 0);
        Assert.Equal(1, count);
        Assert.Equal("b", page.DescribeRow(0, 1));
        Update(page, 100.1);
        Assert.Equal("b", page.DescribeRow(0, 1));
        Update(page, 100.6);
        Assert.Equal("r", page.DescribeRow(0, 1));
    }

    [Fact]
    public void ClickStopsAndContinues()
    {
        using var page = CreatePage("<img src='{0}'>", Animation);
        Update(page, 0);
        Update(page, 1.1);
        Assert.False(FindAnimation(page).Toggle(true, null));
        Update(page, 2.1);
        Assert.Equal("r", page.DescribeRow(0, 1));
        Assert.Null(FindAnimation(page).NextUpdate);

        Assert.False(FindAnimation(page).Toggle(true, null));
        Update(page, 3.1);
        Assert.Equal("r", page.DescribeRow(0, 1));
        Update(page, 4.1);
        Assert.Equal("b", page.DescribeRow(0, 1));
    }

    // Everything looks as if it was finished, but the user can still play a single image.
    [Fact]
    public void HostCanSwitchAnimationsOff()
    {
        using var page = CreatePage("<img src='{0}'>", Animation);
        Update(page, 0);
        page.ChangeAnimations(false);
        Assert.Equal("g", page.DescribeRow(0, 1));
        Update(page, 1, false);
        Assert.Equal("g", page.DescribeRow(0, 1));

        var animation = FindAnimation(page);
        Assert.True(animation.Toggle(false, null));
        page.DrawAgain();
        Assert.Equal("b", page.DescribeRow(0, 1));
        Update(page, 2, false);
        Update(page, 3.1, false);
        Assert.Equal("r", page.DescribeRow(0, 1));

        animation.ForgetUserChoice();
        page.ChangeAnimations(false);
        Assert.Equal("g", page.DescribeRow(0, 1));
        page.ChangeAnimations(true);
        Assert.NotEqual("g", page.DescribeRow(0, 1));
    }

    // The number of the host counts for this file, too. After the end, a click starts again.
    [Fact]
    public void HostLimitsRepetitions()
    {
        using var page = CreatePage("<img src='{0}'>", Animation);
        page.ChangeAnimations(true, 1);
        Update(page, 0);
        Update(page, 1.1);
        Assert.Equal("r", page.DescribeRow(0, 1));
        Update(page, 2.1);
        Assert.Equal("g", page.DescribeRow(0, 1));
        Assert.True(FindAnimation(page).Toggle(true, 1));
        page.DrawAgain();
        Assert.Equal("b", page.DescribeRow(0, 1));
    }

    [Fact]
    public void ReducedMotionIsKnown()
    {
        const string StyleSheet = "rect { fill: blue } @media (prefers-reduced-motion) { rect { fill: red } }";
        using var page = CreatePage("<img src='{0}'>", StyleSheet);
        Assert.Equal("b", page.DescribeRow(0, 1));
        page.Images.HasReducedMotion = true;
        page.ChangeAnimations(false);
        page.Page.Tree.Document.Body!.SetAttribute("class", "a");
        page.Draw();
        Assert.Equal("r", page.DescribeRow(0, 1));
        Assert.Empty(page.Images.GetAnimations());
    }

    [Fact]
    public void ImagesInFileMove()
    {
        const int FrameTime = 50;
        const int MaximumSeconds = 10;
        using var page = CreatePage("<img src='{0}'>", "", CreateMovingImage(FrameTime));
        Assert.Equal("r", page.DescribeRow(0, 1));
        var animation = FindAnimation(page);
        var time = TimeSpan.Zero;
        animation.Update(time, true, null);
        Assert.Equal(TimeSpan.FromMilliseconds(FrameTime), animation.NextUpdate);

        // Another thread prepares the next frame, which needs a moment.
        var clock = Stopwatch.StartNew();
        time += TimeSpan.FromMilliseconds(FrameTime);
        while (!animation.Update(time, true, null))
        {
            Assert.True(clock.Elapsed.TotalSeconds < MaximumSeconds);
        }

        page.DrawAgain();
        Assert.Equal("b", page.DescribeRow(0, 1));
        Assert.False(animation.Toggle(true, null));
        Assert.False(animation.Update(TimeSpan.FromHours(1), true, null));
        Assert.Null(animation.NextUpdate);
        page.DrawAgain();
        Assert.Equal("b", page.DescribeRow(0, 1));
    }

    // Paper has files of its own, which show the first frame of images, and the end of the animations in style sheets.
    [Fact]
    public void PaperShowsStillFiles()
    {
        using var moving = CreatePage("<img src='{0}'>", Animation, CreateMovingImage(50) + "<rect x=\"20\" width=\"40\" height=\"10\"/>");
        using var paper = new DrawnPage("");
        paper.Images.HasStillImages = true;
        paper.Images.CopyImages(moving.Images);
        paper.Page.Tree.Document.Body!.AppendChild(paper.Page.Tree.Document.ImportNode(moving.Page.Tree.Document.Body!.FirstChild!, true));
        paper.Draw();
        Assert.Equal("rrgg", paper.DescribeRow(0, 4));
        Assert.Empty(paper.Images.GetAnimations().OfType<FrameAnimation>());
        Assert.Equal("rrbb", moving.DescribeRow(0, 4));
    }

    [Fact]
    public void StillFileHasNoAnimation()
    {
        using var page = CreatePage("<img src='{0}'>", "rect { fill: blue }");
        Assert.Equal("b", page.DescribeRow(0, 1));
        Assert.Empty(page.Images.GetAnimations());
    }

    private static string CreateMovingImage(int frameTime)
    {
        var file = new GifBuilder(20, 10, 0).Add(1, frameTime).Add(3, frameTime).Build();
        return $"<image width=\"20\" height=\"10\" href=\"data:image/gif;base64,{Convert.ToBase64String(file)}\"/>";
    }

    private static DrawnPage CreatePage(string markup, string styleSheet, string content = Drawing)
    {
        var file = $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"40\" height=\"10\"><style>{styleSheet}</style>{content}</svg>";
        var address = $"data:image/svg+xml;base64,{Convert.ToBase64String(Encoding.UTF8.GetBytes(file))}";
        var page = new DrawnPage(markup.Replace("{0}", address, StringComparison.Ordinal));
        page.ChangeAnimations(true);
        return page;
    }

    private static ImageAnimation FindAnimation(DrawnPage page)
    {
        return Assert.Single(page.Images.GetAnimations());
    }

    private static void Update(DrawnPage page, double seconds, bool playsAutomatically = true)
    {
        foreach (var animation in page.Images.GetAnimations())
        {
            animation.Update(TimeSpan.FromSeconds(seconds), playsAutomatically, null);
        }

        page.DrawAgain();
    }
}
