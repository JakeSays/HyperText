namespace HyperText.Ui.Common.Input;

// The keys with a meaning in the viewer or the editor. The numbers are those of the enumeration
// "Key" in Avalonia and WPF. A toolkit can pass on the numbers of all other keys, too: they only
// have an effect if a shortcut of the application contains them.
internal enum InputKey
{
    None = 0,
    Back = 2,
    Tab = 3,
    Enter = 6,
    Escape = 13,
    Space = 18,
    PageUp = 19,
    PageDown = 20,
    End = 21,
    Home = 22,
    Left = 23,
    Up = 24,
    Right = 25,
    Down = 26,
    Insert = 31,
    Delete = 32,
    D5 = 39,
    D7 = 41,
    D8 = 42,
    D9 = 43,
    A = 44,
    B = 45,
    C = 46,
    E = 48,
    I = 52,
    L = 55,
    R = 61,
    U = 64,
    V = 65,
    X = 67,
    Y = 68,
    Z = 69,

    // The keys of the number pad for calculations
    Add = 85,
    Subtract = 87,
    Decimal = 88,

    F4 = 93,
    OemPlus = 141,
    OemMinus = 143,
    OemPeriod = 144,
    OemOpenBrackets = 149,
    OemPipe = 150,
    OemCloseBrackets = 151,
    OemBackslash = 154,
}
