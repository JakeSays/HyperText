using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Std.Html.Controls.Viewer;

namespace Std.Html.Controls.Tests.Viewer;

// A window with a viewer between two buttons
internal sealed class ViewerWindow
{
    private const double Width = 500;
    private const double Height = 300;

    private readonly Window _window;

    public HtmlViewer Viewer { get; } = new();

    public ScrollViewer Scroller { get; }

    public Button FirstButton { get; } = new() { Content = "first" };

    public Button LastButton { get; } = new() { Content = "last" };

    private ViewerWindow()
    {
        Scroller = new ScrollViewer { Content = Viewer };
        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), Children = { FirstButton, Scroller, LastButton } };
        Grid.SetRow(Scroller, 1);
        Grid.SetRow(LastButton, 2);
        _window = new Window { Width = Width, Height = Height, Content = grid };
    }

    // Displays a message and runs a test with it. The lines are 20 pixels high, and the text starts at the edge of the control.
    public static Task Run(string markup, Action<ViewerWindow> test)
    {
        const string Style = "<!DOCTYPE html><style>body { margin: 0; font-size: 14px; line-height: 20px }</style>";
        return TestApplication.Run(async () =>
        {
            var window = new ViewerWindow();
            window._window.Show();
            await window.Viewer.Load(Style + markup);
            Dispatcher.UIThread.RunJobs();
            test(window);
            window._window.Close();
        });
    }

    public void Press(Key key, KeyModifiers modifiers = KeyModifiers.None)
    {
        _window.KeyPress(key, (RawInputModifiers)modifiers, PhysicalKey.None, null);
        _window.KeyRelease(key, (RawInputModifiers)modifiers, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }

    // The point is relative to the viewer.
    public void Click(double x, double y, int count = 1)
    {
        var point = Viewer.TranslatePoint(new Point(x, y), _window)!.Value;
        _window.MouseMove(point);
        for (var i = 0; i < count; i++)
        {
            _window.MouseDown(point, MouseButton.Left);
            _window.MouseUp(point, MouseButton.Left);
        }

        Dispatcher.UIThread.RunJobs();
    }
}
