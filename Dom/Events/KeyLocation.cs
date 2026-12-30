namespace HyperText.Dom.Events;

/// <summary>Which one of several keys with the same meaning was pressed.</summary>
public enum KeyLocation
{
    /// <summary>The only one, or the one at the usual place.</summary>
    Standard = 0,

    /// <summary>The left one.</summary>
    Left = 1,

    /// <summary>The right one.</summary>
    Right = 2,

    /// <summary>The one in the block of digits.</summary>
    Numpad = 3,
}
