using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Avalonia.Threading;
using HyperText.Layout.Loading;
using HyperText.Painting.Loading;
using SkiaSharp;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// What the user reads stays at its place on the screen when the message changes above it.
public sealed class ScrollAnchorTests
{
    private const int PictureHeight = 200;
    private const int LineCount = 40;
    private const int LineHeight = 20;
    private const string Picture = "<img src='cid:a' style='display: block'>";

    private static readonly string Lines = string.Concat(Enumerable.Range(0, LineCount).Select(number => $"<div>Line {number}</div>"));

    // Pictures are red and 200 pixels high. They arrive when the test delivers them.
    private sealed class PictureProvider : ResourceProvider
    {
        private readonly Dictionary<string, TaskCompletionSource<ResourceContent?>> _requests = new(StringComparer.Ordinal);

        public override Task<ResourceContent?> Load(ResourceRequest request, CancellationToken cancellationToken)
        {
            var source = new TaskCompletionSource<ResourceContent?>();
            _requests.Add(request.Uri, source);
            return source.Task;
        }

        public void Deliver(string text)
        {
            using var bitmap = new SKBitmap(20, PictureHeight);
            bitmap.Erase(SKColors.Red);
            using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
            _requests[text].SetResult(new ResourceContent(data.ToArray()));
        }
    }

    [Fact]
    public Task PictureAboveDoesNotMoveTheText()
    {
        return Run(Picture + Lines, async (window, provider) =>
        {
            Scroll(window, FindTop(window, 20));
            Assert.Null(window.Viewer.AnchoredPosition);
            await Deliver(window, provider, "cid:a");
            Assert.Equal((20 * LineHeight) + PictureHeight, window.Scroller.Offset.Y);
            Assert.Equal(window.Scroller.Offset.Y, window.Viewer.AnchoredPosition);
            Assert.Equal(FindTop(window, 20), window.Scroller.Offset.Y);
        });
    }

    // The edge of the window is inside a line, so the next line stays in its place.
    [Fact]
    public Task CutLineDoesNotMove()
    {
        return Run(Picture + Lines, async (window, provider) =>
        {
            Scroll(window, FindTop(window, 20) + 7);
            await Deliver(window, provider, "cid:a");
            Assert.Equal(FindTop(window, 20) + 7, window.Scroller.Offset.Y);
        });
    }

    [Fact]
    public Task PictureBelowDoesNotScroll()
    {
        return Run(Lines + Picture, async (window, provider) =>
        {
            Scroll(window, 400);
            await Deliver(window, provider, "cid:a");
            Assert.Equal(400, window.Scroller.Offset.Y);
        });
    }

    // At the start of the message, the user should see the picture.
    [Fact]
    public Task PictureAtTheStartPushesTheTextDown()
    {
        return Run(Picture + Lines, async (window, provider) =>
        {
            await Deliver(window, provider, "cid:a");
            Assert.Equal(0, window.Scroller.Offset.Y);
            Assert.Equal(Colors.Red, window.FindPixel(5, 100));
        });
    }

    // The text does not move, although the picture is before it in the document.
    [Fact]
    public Task PictureInAnotherColumnDoesNotScroll()
    {
        return Run($"<table cellspacing=0 cellpadding=0><tr valign=top><td>{Picture}</td><td>{Lines}</td></tr></table>", async (window, provider) =>
        {
            Scroll(window, 400);
            await Deliver(window, provider, "cid:a");
            Assert.Equal(400, window.Scroller.Offset.Y);
        });
    }

    // The visible part only contains a picture with a known size, which stays in its place.
    [Fact]
    public Task PictureCountsIfTheUserDoesNotSeeText()
    {
        const string Space = "<div style='height: 500px'></div>";
        return Run(Picture + Space + "<img src='cid:b' width=20 height=100 style='display: block'>" + Space, async (window, provider) =>
        {
            Scroll(window, 450);
            await Deliver(window, provider, "cid:a");
            Assert.Equal(450 + PictureHeight, window.Scroller.Offset.Y);
        });
    }

    // The visible part only contains the background of a box.
    [Fact]
    public Task BoxAtTheEdgeCountsIfNothingElseIsVisible()
    {
        return Run(Picture + "<div style='height: 1500px; background: green'></div>", async (window, provider) =>
        {
            Scroll(window, 450);
            await Deliver(window, provider, "cid:a");
            Assert.Equal(450 + PictureHeight, window.Scroller.Offset.Y);
        });
    }

    [Fact]
    public Task EachPictureCounts()
    {
        const string OtherPictures = "<img src='cid:b' style='display: block'><img src='cid:c' style='display: block'>";
        return Run(Picture + OtherPictures + Lines, async (window, provider) =>
        {
            Scroll(window, FindTop(window, 20));
            await Deliver(window, provider, "cid:b");
            Assert.Equal(FindTop(window, 20), window.Scroller.Offset.Y);
            await Deliver(window, provider, "cid:a");
            await Deliver(window, provider, "cid:c");
            Assert.Equal((20 * LineHeight) + (3 * PictureHeight), window.Scroller.Offset.Y);
        });
    }

    // The new end of the message is above the old place of the text, so the container moves as
    // well.
    [Fact]
    public Task TextStaysWhenTheMessageBecomesShorter()
    {
        return Run(Picture + Lines, async (window, provider) =>
        {
            await Deliver(window, provider, "cid:a");
            Scroll(window, FindTop(window, 24));
            window.Viewer.UserStyleSheet = "img { display: none !important }";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(24 * LineHeight, window.Scroller.Offset.Y);
        });
    }

    // The letters start two pixels below the upper edge of their line, and stay two pixels below
    // the edge of the window.
    [Fact]
    public Task ZoomKeepsTheText()
    {
        const int LetterDistance = 2;
        return Run(Lines, (window, _) =>
        {
            Scroll(window, FindTop(window, 20));
            window.Viewer.Zoom = 2;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal((((20 * LineHeight) + LetterDistance) * 2) - LetterDistance, window.Scroller.Offset.Y);
            window.Viewer.Zoom = 1;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(20 * LineHeight, window.Scroller.Offset.Y);
            return Task.CompletedTask;
        });
    }

    // The place in the previous message does not say anything about the next one.
    [Fact]
    public Task NextMessageStartsWhereTheHostPutsIt()
    {
        return Run(Lines, async (window, provider) =>
        {
            Scroll(window, FindTop(window, 20));
            await window.Viewer.Load(Picture + Lines);
            window.Scroller.Offset = default;
            Dispatcher.UIThread.RunJobs();
            await Deliver(window, provider, "cid:a");
            Assert.Equal(0, window.Scroller.Offset.Y);
        });
    }

    private static Task Run(string markup, Func<ViewerWindow, PictureProvider, Task> test)
    {
        return ViewerWindow.Run("", async window =>
        {
            const string Style = "<!DOCTYPE html><style>body { margin: 0; font-size: 14px; line-height: 20px }</style>";
            var provider = new PictureProvider();
            window.Viewer.ResourceProvider = provider;
            await window.Viewer.Load(Style + markup);
            Dispatcher.UIThread.RunJobs();
            await test(window, provider);
        });
    }

    private static void Scroll(ViewerWindow window, double offset)
    {
        window.Scroller.Offset = new Vector(0, offset);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(offset, window.Scroller.Offset.Y);
    }

    // The lines are at the end of the message.
    private static double FindTop(ViewerWindow window, int line)
    {
        return window.Viewer.Bounds.Height - ((LineCount - line) * LineHeight * window.Viewer.Zoom);
    }

    // Returns when the message has another height, or when this was its last file.
    private static async Task Deliver(ViewerWindow window, PictureProvider provider, string uri)
    {
        var height = window.Viewer.Bounds.Height;
        provider.Deliver(uri);
        for (var i = 0; i < 100 && window.Viewer.Bounds.Height == height && window.Viewer.IsLoadingResources; i++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
            Dispatcher.UIThread.RunJobs();
        }

        Dispatcher.UIThread.RunJobs();
    }
}
