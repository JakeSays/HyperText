namespace HyperText.Dom.Events;

/// <summary>The button of a pointer that an event is about.</summary>
public enum EventButton
{
    /// <summary>
    /// The event is not about a button, for example because the pointer only moved.
    /// </summary>
    None = -1,

    /// <summary>The main button, which is usually the left one.</summary>
    Main = 0,

    /// <summary>The middle button or the wheel.</summary>
    Auxiliary = 1,

    /// <summary>The button for context menus, which is usually the right one.</summary>
    Secondary = 2,

    /// <summary>The button that goes back.</summary>
    Back = 3,

    /// <summary>The button that goes forward.</summary>
    Forward = 4,

    /// <summary>The eraser of a pen.</summary>
    Eraser = 5,
}
