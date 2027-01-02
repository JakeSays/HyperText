using System;
using System.Threading.Tasks;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Html;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Tests.Hosting;

// A window with a single control in a container. All points are relative to the window.
internal sealed class MemoryWindow<TController>
    where TController : HtmlController
{
    // How often the user presses a mouse button at the same place in a short time
    private readonly ClickCounter _clickCounter = new(TimeSpan.FromMilliseconds(500), 4);

    public MemoryHost Host { get; } = new();

    public TController Controller { get; }

    public MemoryScrollArea Scroller { get; }

    public MemoryWindow(Func<ControllerHost, TController> createController)
    {
        Scroller = new MemoryScrollArea(Host);
        Host.Scroller = Scroller;
        Controller = createController(Host);
        Controller.SelectSpacesAfterWords = false;
        Host.Controller = Controller;
        Controller.ChangeViewport(Host.WindowSize);
    }

    // Runs everything that waits for the thread, and the layout.
    public async Task Settle()
    {
        const int RoundCount = 3;
        for (var i = 0; i < RoundCount; i++)
        {
            await Task.Yield();
            Host.UpdateLayout();
        }
    }

    // The user drags the edge of the window.
    public void ChangeWidth(double width)
    {
        Host.WindowSize = new ViewSize(width, Host.WindowSize.Height);
        Controller.ChangeViewport(Host.WindowSize);
        Host.UpdateLayout();
    }

    // The user moves the thumb of the container.
    public void ScrollTo(double top)
    {
        Scroller.MoveTo(new ViewVector(0, top));
        Controller.ChangeViewport(Host.WindowSize);
        Host.UpdateLayout();
    }

    public bool PressKey(InputKey key, InputModifiers modifiers = InputModifiers.None)
    {
        var isUsed = Controller.PressKey(new KeyInput(key, modifiers));
        Controller.ReleaseKey(new KeyInput(key, modifiers));
        Host.UpdateLayout();
        return isUsed;
    }

    public void Type(string text)
    {
        Controller.EnterText(text);
        Host.UpdateLayout();
    }

    public void MoveMouse(double x, double y, PointerButtons pressedButtons = PointerButtons.None)
    {
        Controller.MovePointer(CreateInput(x, y, pressedButtons, PointerButtons.None, 0));
        Host.UpdateLayout();
    }

    public void PressMouse(double x, double y)
    {
        var clickCount = _clickCounter.Count(new ViewPoint(x, y), PointerButtons.Left, Host.Time);
        Controller.PressPointer(CreateInput(x, y, PointerButtons.Left, PointerButtons.None, clickCount));
        Host.UpdateLayout();
    }

    public void ReleaseMouse(double x, double y)
    {
        Controller.ReleasePointer(CreateInput(x, y, PointerButtons.None, PointerButtons.Left, 0));
        Host.UpdateLayout();
    }

    public void Click(double x, double y, int count = 1)
    {
        MoveMouse(x, y);
        for (var i = 0; i < count; i++)
        {
            PressMouse(x, y);
            ReleaseMouse(x, y);
        }
    }

    private PointerInput CreateInput(double x, double y, PointerButtons pressedButtons, PointerButtons releasedButton, int clickCount)
    {
        var point = new ViewPoint(x, y);
        return new PointerInput(Scroller.ConvertToControl(point)!.Value, point, pressedButtons, releasedButton, InputModifiers.None, clickCount, true);
    }
}
