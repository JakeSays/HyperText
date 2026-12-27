using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using Std.Html.Controls.Editor;
using Std.Html.Parsing;

namespace Std.Html.Controls.Tests.Editor;

// A window with an editor and a button below it
internal sealed class EditorWindow
{
    private const double Width = 500;
    private const double Height = 300;

    private readonly Window _window;

    public HtmlEditor Editor { get; } = new() { CheckSpelling = false };

    public Button Button { get; } = new() { Content = "last" };

    // The content of the body
    public string Markup => Editor.Document!.Body!.InnerHtml;

    private EditorWindow()
    {
        var scroller = new ScrollViewer { Content = Editor };
        var grid = new Grid { RowDefinitions = new RowDefinitions("*,Auto"), Children = { scroller, Button } };
        Grid.SetRow(Button, 1);
        _window = new Window { Width = Width, Height = Height, Content = grid };
    }

    // Opens a draft, and puts the focus into it. The caret is at the start.
    public static Task Run(string markup, Func<EditorWindow, Task> test)
    {
        return TestApplication.Run(async () =>
        {
            var window = new EditorWindow();
            window._window.Show();
            await window.Editor.LoadDraft(markup);
            window.Editor.Focus();
            Dispatcher.UIThread.RunJobs();
            await test(window);
            window._window.Close();
        });
    }

    public static Task Run(string markup, Action<EditorWindow> test)
    {
        return Run(markup, window =>
        {
            test(window);
            return Task.CompletedTask;
        });
    }

    // Waits until all changes are on the screen.
    public void Update()
    {
        Dispatcher.UIThread.RunJobs();
    }

    // The color at a point of the window
    public Color FindPixel(int x, int y)
    {
        const int BytesPerPixel = 4;
        using var picture = _window.CaptureRenderedFrame()!;
        using var pixels = picture.Lock();
        var pixel = new byte[BytesPerPixel];
        Marshal.Copy(pixels.Address + (y * pixels.RowBytes) + (x * BytesPerPixel), pixel, 0, BytesPerPixel);
        return pixels.Format == PixelFormat.Bgra8888
            ? Color.FromRgb(pixel[2], pixel[1], pixel[0])
            : Color.FromRgb(pixel[0], pixel[1], pixel[2]);
    }

    // Each character is a key press of its own, and a line break is the Enter key.
    public void Type(string text)
    {
        const char LineBreak = '\n';
        foreach (var character in text)
        {
            if (character is LineBreak)
            {
                Press(Key.Enter);
            }
            else
            {
                _window.KeyTextInput(character.ToString());
                Dispatcher.UIThread.RunJobs();
            }
        }
    }

    public void Click(int x, int y, KeyModifiers modifiers = KeyModifiers.None)
    {
        var point = new Point(x, y);
        _window.MouseDown(point, MouseButton.Left, (RawInputModifiers)modifiers);
        _window.MouseUp(point, MouseButton.Left, (RawInputModifiers)modifiers);
        Dispatcher.UIThread.RunJobs();
    }

    public void Press(Key key, KeyModifiers modifiers = KeyModifiers.None)
    {
        _window.KeyPress(key, (RawInputModifiers)modifiers, PhysicalKey.None, null);
        _window.KeyRelease(key, (RawInputModifiers)modifiers, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }
}
