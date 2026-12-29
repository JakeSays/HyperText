using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media;
using Avalonia.Threading;
using SkiaSharp;
using Std.Html.Controls.Resources;
using Xunit;

namespace Std.Html.Controls.Tests.Viewer;

public sealed class ResourceLoadingTests
{
    // Files that arrive when the test delivers them
    private sealed class SlowProvider : ResourceProvider
    {
        private readonly Dictionary<string, TaskCompletionSource<ResourceContent?>> _requests = new(StringComparer.Ordinal);

        // The addresses in the order of the requests
        public List<string> Addresses { get; } = [];

        public override Task<ResourceContent?> Load(ResourceRequest request, CancellationToken cancellationToken)
        {
            var source = new TaskCompletionSource<ResourceContent?>();
            Addresses.Add(request.Text);
            _requests[request.Text] = source;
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
                if (e.Property == Messages.MessageControl.IsLoadingResourcesProperty)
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
            Assert.Equal(["cid:first", "cid:second", "cid:third"], provider.Addresses);

            provider.Deliver("cid:third", null);
            await window.WaitForFiles();
            window.Viewer.ReloadResources();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["cid:first", "cid:second", "cid:third", "cid:third"], provider.Addresses);
        });
    }

    // The size of the message stays the same from the start to the end, although the text is as wide as the image.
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
            Assert.Equal(2, provider.Addresses.Count);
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
