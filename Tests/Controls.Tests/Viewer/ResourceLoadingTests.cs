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

        public override Task<ResourceContent?> Load(ResourceRequest request, CancellationToken cancellationToken)
        {
            var source = new TaskCompletionSource<ResourceContent?>();
            _requests.Add(request.Text, source);
            return source.Task;
        }

        public bool IsRequested(string text)
        {
            return _requests.ContainsKey(text);
        }

        public void Deliver(string text, byte[]? content)
        {
            _requests[text].SetResult(content is null
                ? null
                : new ResourceContent(content));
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
            await WaitUntilComplete(viewer);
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
            await WaitUntilComplete(window.Viewer);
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
            await WaitUntilComplete(window.Viewer);
        });
    }

    private static async Task WaitUntilComplete(Messages.MessageControl viewer)
    {
        for (var i = 0; i < 200 && viewer.IsLoadingResources; i++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        Assert.False(viewer.IsLoadingResources);
    }

    private static byte[] CreatePicture()
    {
        using var bitmap = new SKBitmap(20, 20);
        bitmap.Erase(SKColors.Red);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
