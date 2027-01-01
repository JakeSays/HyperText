using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using HyperText.Layout.Loading;
using HyperText.Painting.Loading;
using HyperText.Ui.Avalonia.Editor;
using HyperText.Ui.Avalonia.Email;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// The shape of the mouse pointer
public sealed class CursorTests
{
    private const string Drawing = "<svg xmlns='http://www.w3.org/2000/svg' width='20' height='20'/>";

    // The names that Avalonia uses
    private const string Image = "BitmapCursor";
    private const string Hand = "Hand";
    private const string Arrow = "Arrow";
    private const string Hidden = "None";

    // A file that arrives after a call of "Deliver"
    private sealed class SlowProvider : ResourceProvider
    {
        private readonly TaskCompletionSource<ResourceContent?> _file = new();

        public List<string> Uris { get; } = [];

        public override Task<ResourceContent?> Load(ResourceRequest request, CancellationToken cancellationToken)
        {
            Uris.Add(request.ResolvedUri);
            return _file.Task;
        }

        public void Deliver(string file)
        {
            _file.SetResult(new ResourceContent(Encoding.UTF8.GetBytes(file)));
        }
    }

    // As in browsers, the image cannot hide anything outside the page.
    [Fact]
    public Task ImageReplacesPointerInsideOfPage()
    {
        return ViewerWindow.Run(CreateMarkup("10 10, pointer"), static window =>
        {
            window.MoveMouse(100, 100);
            Assert.Equal(Image, FindName(window));
            window.MoveMouse(5, 100);
            Assert.Equal(Hand, FindName(window));
            window.MoveMouse(100, 5);
            Assert.Equal(Hand, FindName(window));
            window.MoveMouse(12, 12);
            Assert.Equal(Image, FindName(window));
        });
    }

    [Fact]
    public Task PointerStaysTheSameObject()
    {
        return ViewerWindow.Run(CreateMarkup("10 10, pointer"), static window =>
        {
            window.MoveMouse(100, 100);
            var cursor = window.Viewer.Cursor;
            window.MoveMouse(101, 100);
            Assert.Same(cursor, window.Viewer.Cursor);
        });
    }

    [Fact]
    public Task HostCanForbidImages()
    {
        return ViewerWindow.Run(CreateMarkup("10 10, pointer"), static window =>
        {
            window.MoveMouse(100, 100);
            window.Viewer.UseCustomCursors = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Hand, FindName(window));
            window.Viewer.UseCustomCursors = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Image, FindName(window));
        });
    }

    [Fact]
    public Task HostCanForbidHiddenPointer()
    {
        return ViewerWindow.Run("<div style='height: 200px; cursor: none'></div>", static window =>
        {
            window.MoveMouse(100, 100);
            Assert.Equal(Hidden, FindName(window));
            window.Viewer.UseCustomCursors = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Arrow, FindName(window));
        });
    }

    // The page requests the image before the mouse is there, and the pointer changes when it
    // arrives.
    [Fact]
    public Task ArrivedImageReplacesPointer()
    {
        return ViewerWindow.Run("", static async window =>
        {
            var provider = new SlowProvider();
            window.Viewer.ResourceProvider = provider;
            await window.Viewer.Load("<div style='height: 200px; cursor: url(cid:a) 10 10, pointer'></div>");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("cid:a", Assert.Single(provider.Uris));

            window.MoveMouse(100, 100);
            Assert.Equal(Hand, FindName(window));
            provider.Deliver(Drawing);
            await window.WaitForFiles();
            Assert.Equal(Image, FindName(window));
            Assert.Single(provider.Uris);
        });
    }

    [Fact]
    public Task ForbiddenImageIsNotRequested()
    {
        return ViewerWindow.Run("", static async window =>
        {
            var provider = new SlowProvider();
            window.Viewer.ResourceProvider = provider;
            window.Viewer.UseCustomCursors = false;
            await window.Viewer.Load("<div style='height: 200px; cursor: url(cid:a) 10 10, pointer'></div>");
            Dispatcher.UIThread.RunJobs();
            window.MoveMouse(100, 100);
            Assert.Empty(provider.Uris);
            Assert.Equal(Hand, FindName(window));
        });
    }

    // Shapes do not have boxes, so the page only knows about their images when the mouse is there.
    [Fact]
    public Task ShapeCanHaveItsOwnPointer()
    {
        const string Markup =
            "<svg width=200 height=200 style='display: block'><rect width=200 height=200 style='cursor: url(cid:a), pointer'/></svg>";
        return ViewerWindow.Run("", static async window =>
        {
            var provider = new SlowProvider();
            window.Viewer.ResourceProvider = provider;
            await window.Viewer.Load(Markup);
            window.MoveMouse(100, 100);
            Assert.Equal("cid:a", Assert.Single(provider.Uris));
            provider.Deliver(Drawing);
            await window.WaitForFiles();
            Assert.Equal(Image, FindName(window));
        });
    }

    // The next message starts with the usual pointer.
    [Fact]
    public Task RemovedMessageRemovesPointer()
    {
        return ViewerWindow.Run(CreateMarkup("10 10, pointer"), static window =>
        {
            window.MoveMouse(100, 100);
            window.Viewer.Clear();
            Assert.Null(window.Viewer.Cursor);
        });
    }

    [Fact]
    public Task EmailEditorKeepsUsualPointer()
    {
        return TestApplication.Run(static () =>
        {
            Assert.False(new EmailEditor().UseCustomCursors);
            Assert.True(new HtmlEditor().UseCustomCursors);
            return Task.CompletedTask;
        });
    }

    private static string CreateMarkup(string end)
    {
        return $"<div style=\"height: 200px; cursor: url(&quot;data:image/svg+xml,{Drawing.Replace("#", "%23")}&quot;) {end}\"></div>";
    }

    private static string? FindName(ViewerWindow window)
    {
        return window.Viewer.Cursor?.ToString();
    }
}
