using System;
using HyperText.Painting.Pages;
using HyperText.Ui.Common.Hosting;

namespace HyperText.Ui.Common.Html;

// Keeps up with the mouse while the user changes the width of the window. Only the boxes near the
// visible part of a large page get a new layout with each step, and all others follow after the
// last one.
public abstract partial class HtmlController
{
    private static readonly TimeSpan ResizePause = TimeSpan.FromMilliseconds(250);

    private ControllerTimer? _resizeTimer;

    private void WaitForResize(RenderedPage page, RenderedPage? previousPage)
    {
        if (page.IsComplete)
        {
            _resizeTimer?.Stop();
            return;
        }

        _resizeTimer ??= CreateResizeTimer();
        if (page.Root.Size.Width != previousPage?.Root.Size.Width)
        {
            _resizeTimer.Stop();
        }

        _resizeTimer.Start();
    }

    private ControllerTimer CreateResizeTimer()
    {
        var timer = Host.CreateTimer(ResizePause);
        timer.Tick += () =>
        {
            timer.Stop();
            if (_loadedDocument?.CompletePage() is true)
            {
                Host.RequestLayout();
                Host.RequestDrawing();
            }
        };
        return timer;
    }
}
