using HyperText.Ui.Common.Geometry;

namespace HyperText.Ui.Common.Input;

// A movement or a button of the mouse, or the same from a pen or a finger
internal sealed class PointerInput
{
    // The place in the control
    public ViewPoint Position { get; }

    // The place in the window. It stays the same while the control moves below the mouse.
    public ViewPoint WindowPosition { get; }

    // The buttons that the user holds
    public PointerButtons PressedButtons { get; }

    // The button that the user has just released, or none
    public PointerButtons ReleasedButton { get; }

    public InputModifiers Modifiers { get; }

    // How often the user has pressed the button at this place in a short time
    public int ClickCount { get; }

    // Whether the device is a mouse. A pen and a finger can also scroll.
    public bool IsMouse { get; }

    public bool IsLeftPressed => (PressedButtons & PointerButtons.Left) != 0;

    public bool IsMiddlePressed => (PressedButtons & PointerButtons.Middle) != 0;

    public bool IsLeftReleased => ReleasedButton is PointerButtons.Left;

    public PointerInput(
        ViewPoint position,
        ViewPoint windowPosition,
        PointerButtons pressedButtons,
        PointerButtons releasedButton,
        InputModifiers modifiers,
        int clickCount,
        bool isMouse)
    {
        Position = position;
        WindowPosition = windowPosition;
        PressedButtons = pressedButtons;
        ReleasedButton = releasedButton;
        Modifiers = modifiers;
        ClickCount = clickCount;
        IsMouse = isMouse;
    }
}
