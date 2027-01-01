using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using HyperText.Painting.Printing;
using HyperText.Ui.Avalonia.Printing;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Printing;

public sealed class PrintPreviewTests
{
    private const string Markup = "<!DOCTYPE html><style>body { margin: 0 } div { height: 100px; print-color-adjust: exact }</style>"
        + "<div style='background: #f00'></div><div style='background: #0f0'></div><div style='background: #00f'></div>";

    [Fact]
    public Task PagesAreBelowEachOther()
    {
        return Run((preview, _) =>
        {
            Assert.Equal(new Rect(100, 10, 100, 100), preview.FindPageBounds(0));
            Assert.Equal(new Rect(100, 120, 100, 100), preview.FindPageBounds(1));
            Assert.Equal(new Size(300, 340), preview.Bounds.Size);
            preview.Zoom = 2;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new Rect(50, 220, 200, 200), preview.FindPageBounds(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => preview.FindPageBounds(3));
            preview.Document = null;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, preview.DesiredSize.Height);
        });
    }

    [Fact]
    public Task ScrollingChangesTheCurrentPage()
    {
        return Run((preview, _) =>
        {
            Assert.Equal(0, preview.CurrentPage);
            preview.ScrollToPage(2);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, preview.CurrentPage);
            preview.ScrollToPage(1);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, preview.CurrentPage);
        });
    }

    [Fact]
    public Task ZoomFitsThePages()
    {
        return Run((preview, _) =>
        {
            Assert.Equal(2.8, preview.FindFittingZoom(new Size(300, 120), false));
            Assert.Equal(1, preview.FindFittingZoom(new Size(300, 120), true));
        });
    }

    [Fact]
    public Task PagesAreVisible()
    {
        return Run((_, window) =>
        {
            using var picture = window.CaptureRenderedFrame()!;
            Assert.Equal(Colors.Red, FindPixel(picture, 150, 50));
            Assert.Equal(Colors.Black, FindPixel(picture, 50, 50));
        });
    }

    private static Task Run(Action<PrintPreview, Window> test)
    {
        return TestApplication.Run(async () =>
        {
            var options = new PrintOptions { PaperSize = new PaperSize(100, 100), Margins = new PageMargins(0) };
            var preview = new PrintPreview
            {
                Document = await PaginatedDocument.Create(new PrintableDocument(Markup), options, TestContext.Current.CancellationToken),
                Spacing = 10,
            };
            var window = new Window { Width = 300, Height = 120, Background = Brushes.Black, Content = new ScrollViewer { Content = preview } };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            test(preview, window);
            window.Close();
        });
    }

    private static Color FindPixel(WriteableBitmap picture, int x, int y)
    {
        const int BytesPerPixel = 4;
        using var pixels = picture.Lock();
        var pixel = new byte[BytesPerPixel];
        Marshal.Copy(pixels.Address + (y * pixels.RowBytes) + (x * BytesPerPixel), pixel, 0, BytesPerPixel);
        return pixels.Format == PixelFormat.Bgra8888
            ? Color.FromRgb(pixel[2], pixel[1], pixel[0])
            : Color.FromRgb(pixel[0], pixel[1], pixel[2]);
    }
}
