using System;

namespace HyperText.Dom.Events;

/// <summary>The buttons of a pointer that were pressed during an event.</summary>
[Flags]
public enum EventButtons
{
    /// <summary>No button.</summary>
    None = 0,

    /// <summary>The main button, which is usually the left one.</summary>
    Main = 0x1,

    /// <summary>The button for context menus, which is usually the right one.</summary>
    Secondary = 0x2,

    /// <summary>The middle button or the wheel.</summary>
    Auxiliary = 0x4,

    /// <summary>The button that goes back.</summary>
    Back = 0x8,

    /// <summary>The button that goes forward.</summary>
    Forward = 0x10,

    /// <summary>The eraser of a pen.</summary>
    Eraser = 0x20,
}
