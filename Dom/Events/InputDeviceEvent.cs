namespace HyperText.Dom.Events;

/// <summary>
/// An event of the keyboard, the mouse or a touch screen, together with the state of the modifier
/// keys.
/// </summary>
public abstract class InputDeviceEvent : UiEvent
{
    /// <summary>The modifier keys that were pressed or locked.</summary>
    public EventModifiers Modifiers { get; private set; }

    /// <summary>Whether the control key was pressed.</summary>
    public bool IsControlPressed => Modifiers.HasFlag(EventModifiers.Control);

    /// <summary>Whether the shift key was pressed.</summary>
    public bool IsShiftPressed => Modifiers.HasFlag(EventModifiers.Shift);

    /// <summary>Whether the alt key was pressed.</summary>
    public bool IsAltPressed => Modifiers.HasFlag(EventModifiers.Alt);

    /// <summary>Whether the Windows key or the command key was pressed.</summary>
    public bool IsMetaPressed => Modifiers.HasFlag(EventModifiers.Meta);

    private protected InputDeviceEvent(string type, InputDeviceEventOptions? options)
        : base(type, options)
    {
        Modifiers = options?.Modifiers ?? EventModifiers.None;
    }

    /// <summary>
    /// Checks the state of a modifier key by the name that the UI Events standard defines.
    /// </summary>
    /// <param name="keyName">The name, such as <c>Control</c> or <c>CapsLock</c>.</param>
    /// <returns>Whether the key was pressed or locked. False for any other name.</returns>
    public bool GetModifierState(string keyName)
    {
        var modifier = keyName switch
        {
            "Alt" => EventModifiers.Alt,
            "AltGraph" => EventModifiers.AltGraph,
            "CapsLock" => EventModifiers.CapsLock,
            "Control" => EventModifiers.Control,
            "Fn" => EventModifiers.Function,
            "FnLock" => EventModifiers.FunctionLock,
            "Hyper" => EventModifiers.Hyper,
            "Meta" => EventModifiers.Meta,
            "NumLock" => EventModifiers.NumLock,
            "ScrollLock" => EventModifiers.ScrollLock,
            "Shift" => EventModifiers.Shift,
            "Super" => EventModifiers.Super,
            "Symbol" => EventModifiers.Symbol,
            "SymbolLock" => EventModifiers.SymbolLock,
            _ => EventModifiers.None,
        };
        return (Modifiers & modifier) is not EventModifiers.None;
    }

    private protected override void SetValues(EventOptions options)
    {
        base.SetValues(options);
        if (options is InputDeviceEventOptions values)
        {
            Modifiers = values.Modifiers;
        }
    }
}
