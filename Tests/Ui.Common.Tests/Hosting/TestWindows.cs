using System;
using System.Threading.Tasks;
using HyperText.Ui.Common.Editor;
using HyperText.Ui.Common.Viewer;

namespace HyperText.Ui.Common.Tests.Hosting;

// Displays documents for the tests. Each line is 20 pixels high, and the text starts at the edge of
// the control.
internal static class TestWindows
{
    private const string Style = "<!DOCTYPE html><style>body { margin: 0; font: 14px/20px Arial } p { margin: 0 }</style>";

    public static Task RunViewer(string markup, Func<MemoryWindow<ViewerController>, Task> test)
    {
        return ControllerThread.Run(async () =>
        {
            var window = new MemoryWindow<ViewerController>(static host => new ViewerController(host));
            await window.Controller.Load(Style + markup);
            await window.Settle();
            await test(window);
        });
    }

    public static Task RunViewer(string markup, Action<MemoryWindow<ViewerController>> test)
    {
        return RunViewer(markup, window =>
        {
            test(window);
            return Task.CompletedTask;
        });
    }

    // The editor does not look for dictionaries, and has the focus.
    public static Task RunEditor(string markup, Func<MemoryWindow<EditorController>, Task> test)
    {
        return ControllerThread.Run(async () =>
        {
            var window = new MemoryWindow<EditorController>(static host => new EditorController(host) { CheckSpelling = false });
            await window.Controller.Load(markup);
            window.Host.ChangeFocus(true);
            await window.Settle();
            await test(window);
        });
    }
}
