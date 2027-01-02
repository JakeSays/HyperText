namespace HyperText.Ui.Common.Input;

/// <summary>
/// The keys with a meaning in the viewer or the editor. The numbers are those of the enumeration
/// <c>Key</c> in Avalonia and WPF.
/// </summary>
/// <remarks>
/// A value can also be the number of any other key of that enumeration. Such keys only have an
/// effect if a shortcut of the application contains them.
/// </remarks>
public enum InputKey
{
    /// <summary>No key, or an unknown one.</summary>
    None = 0,

    /// <summary>The Backspace key.</summary>
    Back = 2,

    /// <summary>The Tab key.</summary>
    Tab = 3,

    /// <summary>The Enter key.</summary>
    Enter = 6,

    /// <summary>The Escape key.</summary>
    Escape = 13,

    /// <summary>The space bar.</summary>
    Space = 18,

    /// <summary>The Page Up key.</summary>
    PageUp = 19,

    /// <summary>The Page Down key.</summary>
    PageDown = 20,

    /// <summary>The End key.</summary>
    End = 21,

    /// <summary>The Home key.</summary>
    Home = 22,

    /// <summary>The left arrow.</summary>
    Left = 23,

    /// <summary>The up arrow.</summary>
    Up = 24,

    /// <summary>The right arrow.</summary>
    Right = 25,

    /// <summary>The down arrow.</summary>
    Down = 26,

    /// <summary>The Insert key.</summary>
    Insert = 31,

    /// <summary>The Delete key.</summary>
    Delete = 32,

    /// <summary>The digit 5 above the letters.</summary>
    D5 = 39,

    /// <summary>The digit 7 above the letters.</summary>
    D7 = 41,

    /// <summary>The digit 8 above the letters.</summary>
    D8 = 42,

    /// <summary>The digit 9 above the letters.</summary>
    D9 = 43,

    /// <summary>The letter A.</summary>
    A = 44,

    /// <summary>The letter B.</summary>
    B = 45,

    /// <summary>The letter C.</summary>
    C = 46,

    /// <summary>The letter E.</summary>
    E = 48,

    /// <summary>The letter I.</summary>
    I = 52,

    /// <summary>The letter L.</summary>
    L = 55,

    /// <summary>The letter R.</summary>
    R = 61,

    /// <summary>The letter U.</summary>
    U = 64,

    /// <summary>The letter V.</summary>
    V = 65,

    /// <summary>The letter X.</summary>
    X = 67,

    /// <summary>The letter Y.</summary>
    Y = 68,

    /// <summary>The letter Z.</summary>
    Z = 69,

    /// <summary>The plus sign on the number pad.</summary>
    Add = 85,

    /// <summary>The minus sign on the number pad.</summary>
    Subtract = 87,

    /// <summary>The decimal point on the number pad.</summary>
    Decimal = 88,

    /// <summary>The function key F4.</summary>
    F4 = 93,

    /// <summary>The plus sign beside the letters.</summary>
    OemPlus = 141,

    /// <summary>The minus sign beside the letters.</summary>
    OemMinus = 143,

    /// <summary>The period beside the letters.</summary>
    OemPeriod = 144,

    /// <summary>The opening bracket on a keyboard for English.</summary>
    OemOpenBrackets = 149,

    /// <summary>The backslash on a keyboard for English.</summary>
    OemPipe = 150,

    /// <summary>The closing bracket on a keyboard for English.</summary>
    OemCloseBrackets = 151,

    /// <summary>The additional key beside the left Shift key on European keyboards.</summary>
    OemBackslash = 154,
}
