using System;

namespace HyperText.Dom.Events;

/// <summary>The modifier keys that were pressed or locked during an event.</summary>
[Flags]
public enum EventModifiers
{
    /// <summary>No key.</summary>
    None = 0,

    /// <summary>The control key.</summary>
    Control = 0x1,

    /// <summary>The shift key.</summary>
    Shift = 0x2,

    /// <summary>The alt key, or the option key of a Mac.</summary>
    Alt = 0x4,

    /// <summary>The Windows key, or the command key of a Mac.</summary>
    Meta = 0x8,

    /// <summary>The key for the additional characters of a keyboard.</summary>
    AltGraph = 0x10,

    /// <summary>Caps lock is on.</summary>
    CapsLock = 0x20,

    /// <summary>The function key of a small keyboard.</summary>
    Function = 0x40,

    /// <summary>The function key is locked.</summary>
    FunctionLock = 0x80,

    /// <summary>The hyper key of old keyboards.</summary>
    Hyper = 0x100,

    /// <summary>Num lock is on.</summary>
    NumLock = 0x200,

    /// <summary>Scroll lock is on.</summary>
    ScrollLock = 0x400,

    /// <summary>The super key of old keyboards.</summary>
    Super = 0x800,

    /// <summary>The symbol key of a virtual keyboard.</summary>
    Symbol = 0x1000,

    /// <summary>The symbol key is locked.</summary>
    SymbolLock = 0x2000,
}
