using System;

namespace HyperText.Ui.Common.Input;

// The keys that change the meaning of another key or of the mouse
[Flags]
internal enum InputModifiers
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,

    // The command key of macOS, or the Windows key
    Meta = 8,
}
