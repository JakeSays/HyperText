using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using HyperText.Parsing;
using HyperText.Ui.Avalonia.Email;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Editor;

// A window with an editor and a button below it
internal sealed class EditorWindow
{
    private const double Width = 500;
    private const double Height = 300;

    private readonly Window _window;

    // It has all functions of the general editor, too.
    public EmailEditor Editor { get; } = new() { CheckSpelling = false };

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
            await window.Editor.Load(markup);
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

    // Waits for work in the background, for example after a shortcut.
    public static async Task WaitFor(Func<bool> condition)
    {
        await Wait(condition);
        Assert.True(condition(), "The work in the background did not have the expected result.");
    }

    // Waits until the message has this content.
    public async Task WaitForMarkup(string expected)
    {
        await Wait(() => Markup == expected);
        Assert.Equal(expected, Markup);
    }

    private static async Task Wait(Func<bool> condition)
    {
        const int MaximumWaitCount = 500;
        const int WaitTime = 10;
        for (var i = 0; i < MaximumWaitCount && !condition(); i++)
        {
            await Task.Delay(WaitTime, TestContext.Current.CancellationToken);
            Dispatcher.UIThread.RunJobs();
        }
    }

    // The color at a point of the window
    public Color FindPixel(int x, int y)
    {
        return FindPixels(new PixelRect(x, y, 1, 1))[0];
    }

    // The colors in an area of the window, line by line
    public Color[] FindPixels(PixelRect area)
    {
        const int BytesPerPixel = 4;
        using var picture = _window.CaptureRenderedFrame()!;
        using var pixels = picture.Lock();
        var isBlueFirst = pixels.Format == PixelFormat.Bgra8888;
        var line = new byte[area.Width * BytesPerPixel];
        var colors = new Color[area.Width * area.Height];
        for (var y = 0; y < area.Height; y++)
        {
            Marshal.Copy(pixels.Address + ((area.Y + y) * pixels.RowBytes) + (area.X * BytesPerPixel), line, 0, line.Length);
            for (var x = 0; x < area.Width; x++)
            {
                var pixel = line.AsSpan(x * BytesPerPixel, BytesPerPixel);
                colors[(y * area.Width) + x] = isBlueFirst
                    ? Color.FromRgb(pixel[2], pixel[1], pixel[0])
                    : Color.FromRgb(pixel[0], pixel[1], pixel[2]);
            }
        }

        return colors;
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

    public void ClickRight(int x, int y)
    {
        var point = new Point(x, y);
        _window.MouseDown(point, MouseButton.Right);
        _window.MouseUp(point, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();
    }

    // Moves the selection to another place. The first movement starts the drag, and the second one
    // is a part of it.
    public void DragSelection(int startX, int startY, int endX, int endY, KeyModifiers modifiers = KeyModifiers.None)
    {
        const int Distance = 5;
        var end = new Point(endX, endY);
        _window.MouseMove(new Point(startX, startY));
        _window.MouseDown(new Point(startX, startY), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        _window.MouseMove(new Point(endX + Distance, endY), RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        _window.MouseMove(end, RawInputModifiers.LeftMouseButton | (RawInputModifiers)modifiers);
        Dispatcher.UIThread.RunJobs();
        _window.MouseUp(end, MouseButton.Left, (RawInputModifiers)modifiers);
        Dispatcher.UIThread.RunJobs();
    }

    // Moves something from another program over the editor.
    public void DragOver(int x, int y, IDataTransfer data)
    {
        _window.DragDrop(new Point(x, y), RawDragEventType.DragOver, data, DragDropEffects.Copy);
        Dispatcher.UIThread.RunJobs();
    }

    public void Drop(int x, int y, IDataTransfer data)
    {
        _window.DragDrop(new Point(x, y), RawDragEventType.Drop, data, DragDropEffects.Copy);
        Dispatcher.UIThread.RunJobs();
    }

    // Moves the mouse from one place to another while the left button is down.
    public void Drag(int startX, int startY, int endX, int endY)
    {
        var end = new Point(endX, endY);
        _window.MouseMove(new Point(startX, startY));
        _window.MouseDown(new Point(startX, startY), MouseButton.Left);
        _window.MouseMove(end, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        _window.MouseUp(end, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    public void MoveMouse(int x, int y)
    {
        _window.MouseMove(new Point(x, y));
        Dispatcher.UIThread.RunJobs();
    }

    public void Press(Key key, KeyModifiers modifiers = KeyModifiers.None)
    {
        _window.KeyPress(key, (RawInputModifiers)modifiers, PhysicalKey.None, null);
        _window.KeyRelease(key, (RawInputModifiers)modifiers, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }
}
