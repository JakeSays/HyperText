using System;

namespace HyperText.Ui.Common.Input;

/// <summary>The keys that change the meaning of another key or of the mouse.</summary>
[Flags]
public enum InputModifiers
{
    /// <summary>None of these keys.</summary>
    None = 0,

    /// <summary>The Alt key, or the option key of macOS.</summary>
    Alt = 1,

    /// <summary>The Control key.</summary>
    Control = 2,

    /// <summary>The Shift key.</summary>
    Shift = 4,

    /// <summary>The command key of macOS, or the Windows key.</summary>
    Meta = 8,
}
