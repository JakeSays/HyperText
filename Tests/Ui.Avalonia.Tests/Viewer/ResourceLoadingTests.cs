using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media;
using Avalonia.Threading;
using HyperText.Layout.Loading;
using HyperText.Painting.Loading;
using SkiaSharp;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

public sealed class ResourceLoadingTests
{
    // Files that arrive when the test delivers them
    private sealed class SlowProvider : ResourceProvider
    {
        private readonly Dictionary<string, TaskCompletionSource<ResourceContent?>> _requests = new(StringComparer.Ordinal);

        // The URIs in the order of the requests
        public List<string> Uris { get; } = [];

        public List<string> ResolvedUris { get; } = [];

        public override Task<ResourceContent?> Load(ResourceRequest request, CancellationToken cancellationToken)
        {
            var source = new TaskCompletionSource<ResourceContent?>();
            Uris.Add(request.Uri);
            ResolvedUris.Add(request.ResolvedUri);
            _requests[request.Uri] = source;
            return source.Task;
        }

        public bool IsRequested(string text)
        {
            return _requests.ContainsKey(text);
        }

        public void Postpone(string text)
        {
            _requests[text].SetResult(ResourceContent.NotDownloaded);
        }

        public void Deliver(string text, byte[]? content)
        {
            var result = content is null
                ? null
                : new ResourceContent(content);
            _requests[text].SetResult(result);
        }
    }

    [Fact]
    public Task ReportsWhenAllFilesHaveArrived()
    {
        return ViewerWindow.Run("", async window =>
        {
            var viewer = window.Viewer;
            var provider = new SlowProvider();
            var reports = new List<bool>();
            viewer.ResourceProvider = provider;
            viewer.PropertyChanged += (_, e) =>
            {
                if (e.Property == Html.HtmlControl.IsLoadingResourcesProperty)
                {
                    reports.Add(viewer.IsLoadingResources);
                }
            };
            Assert.False(viewer.IsLoadingResources);
            await viewer.Load("<style>body { margin: 0 } div { height: 30px; background: url(cid:late) }</style><img src='cid:first'><img src='cid:lost'><div class=x></div>");
            Assert.True(viewer.IsLoadingResources);
            Dispatcher.UIThread.RunJobs();
            Assert.True(viewer.IsLoadingResources);
            Assert.True(provider.IsRequested("cid:first"));

            provider.Deliver("cid:first", CreatePicture());
            provider.Deliver("cid:lost", null);
            await Task.Delay(50, TestContext.Current.CancellationToken);
            Dispatcher.UIThread.RunJobs();
            Assert.True(viewer.IsLoadingResources);

            provider.Deliver("cid:late", CreatePicture());
            await window.WaitForFiles();
            Assert.Equal([true, false], reports);
            Assert.Equal(Colors.Red, window.FindPixel(5, 5));
        });
    }

    [Fact]
    public Task MessageThatNeedsNothingIsComplete()
    {
        return ViewerWindow.Run("", async window =>
        {
            window.Viewer.ResourceProvider = new SlowProvider();
            await window.Viewer.Load("<p>text</p>");
            await window.WaitForFiles();
            window.Viewer.Clear();
            Assert.False(window.Viewer.IsLoadingResources);
        });
    }

    // Files for the previous message do not count anymore.
    [Fact]
    public Task NextMessageWaitsForItsOwnFiles()
    {
        return ViewerWindow.Run("", async window =>
        {
            var provider = new SlowProvider();
            window.Viewer.ResourceProvider = provider;
            await window.Viewer.Load("<img src='cid:first'>");
            Dispatcher.UIThread.RunJobs();
            await window.Viewer.Load("<img src='cid:second'>");
            Dispatcher.UIThread.RunJobs();
            provider.Deliver("cid:first", CreatePicture());
            await Task.Delay(50, TestContext.Current.CancellationToken);
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.Viewer.IsLoadingResources);
            provider.Deliver("cid:second", CreatePicture());
            await window.WaitForFiles();
        });
    }

    // A picture that arrives changes the layout, but the host already loads the others.
    [Fact]
    public Task EachFileIsRequestedOnce()
    {
        return ViewerWindow.Run("", async window =>
        {
            var provider = new SlowProvider();
            window.Viewer.ResourceProvider = provider;
            await window.Viewer.Load("<img src='cid:first'><img src='cid:second'><img src='cid:third'>");
            Dispatcher.UIThread.RunJobs();
            provider.Deliver("cid:first", CreatePicture());
            await Task.Delay(50, TestContext.Current.CancellationToken);
            Dispatcher.UIThread.RunJobs();
            provider.Deliver("cid:second", CreatePicture());
            await Task.Delay(50, TestContext.Current.CancellationToken);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["cid:first", "cid:second", "cid:third"], provider.Uris);

            provider.Deliver("cid:third", null);
            await window.WaitForFiles();
            window.Viewer.ReloadResources();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["cid:first", "cid:second", "cid:third", "cid:third"], provider.Uris);
        });
    }

    [Fact]
    public Task ReloadRequestsMissingStyleSheet()
    {
        return ViewerWindow.Run("", async window =>
        {
            var provider = new SlowProvider();
            window.Viewer.ResourceProvider = provider;
            await window.Viewer.Load("<style>body { margin: 0 }</style><link rel=stylesheet href='cid:a'><div style='height: 10px'></div>");
            Dispatcher.UIThread.RunJobs();
            provider.Deliver("cid:a", null);
            await window.WaitForFiles();
            Assert.NotEqual(Colors.Red, window.FindPixel(2, 2));

            window.Viewer.ReloadResources();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["cid:a", "cid:a"], provider.Uris);
            provider.Deliver("cid:a", "div { background: #f00 }"u8.ToArray());
            await window.WaitForFiles();
            Assert.Equal(Colors.Red, window.FindPixel(2, 2));
        });
    }

    // Hosts can look for a file by its URI in the document, for example in the parts of a message.
    [Fact]
    public Task RequestContainsUriOfDocument()
    {
        return ViewerWindow.Run("", async window =>
        {
            var provider = new SlowProvider();
            window.Viewer.ResourceProvider = provider;
            await window.Viewer.Load("<link rel=stylesheet href=' css/a.css '><img src='b.png#c'>", "https://a.example/d/");
            Dispatcher.UIThread.RunJobs();
            provider.Deliver("b.png#c", null);
            provider.Deliver("css/a.css", Encoding.UTF8.GetBytes("@import '../e.css'; @font-face { font-family: f; src: url(f.woff2) } body { font-family: f }"));
            await Task.Delay(50, TestContext.Current.CancellationToken);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["../e.css", "b.png#c", "css/a.css", "f.woff2"], provider.Uris.Order(StringComparer.Ordinal));
            Assert.Equal(
                ["https://a.example/d/b.png", "https://a.example/d/css/a.css", "https://a.example/d/css/f.woff2", "https://a.example/d/e.css"],
                provider.ResolvedUris.Order(StringComparer.Ordinal));
        });
    }

    // The size of the message stays the same from the start to the end, although the text is as
    // wide as the image.
    [Fact]
    public Task PlaceholderKeepsThePlaceOfAnImage()
    {
        return ViewerWindow.Run("", async window =>
        {
            var provider = new SlowProvider();
            window.Viewer.ResourceProvider = provider;
            await window.Viewer.Load("<style>body { margin: 0 }</style><img src='cid:a' width=20 height=20 style='display: block'><p>text</p>");
            Dispatcher.UIThread.RunJobs();
            var height = window.Viewer.DesiredSize.Height;
            provider.Postpone("cid:a");
            await window.WaitForFiles();
            Assert.Equal(height, window.Viewer.DesiredSize.Height);
            Assert.Equal(Color.FromRgb(0xF2, 0xF2, 0xF2), window.FindPixel(2, 2));

            window.Viewer.ShowImagePlaceholders = false;
            Dispatcher.UIThread.RunJobs();
            Assert.NotEqual(Color.FromRgb(0xF2, 0xF2, 0xF2), window.FindPixel(2, 2));
            window.Viewer.ShowImagePlaceholders = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Color.FromRgb(0xF2, 0xF2, 0xF2), window.FindPixel(2, 2));

            // The placeholder stays during the download.
            window.Viewer.ReloadResources();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, provider.Uris.Count);
            Assert.True(window.Viewer.IsLoadingResources);
            Assert.Equal(Color.FromRgb(0xF2, 0xF2, 0xF2), window.FindPixel(2, 2));
            provider.Deliver("cid:a", CreatePicture());
            await window.WaitForFiles();
            Assert.Equal(height, window.Viewer.DesiredSize.Height);
            Assert.Equal(Colors.Red, window.FindPixel(2, 2));
        });
    }

    private static byte[] CreatePicture()
    {
        using var bitmap = new SKBitmap(20, 20);
        bitmap.Erase(SKColors.Red);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
