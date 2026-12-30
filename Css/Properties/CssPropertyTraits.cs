using System;

namespace HyperText.Css.Properties;

// What the style engine and the rule parser have to know about a property.
[Flags]
internal enum CssPropertyTraits : ushort
{
    None = 0,

    // An element that does not have a value of its own has the value of its parent.
    Inherited = 1,

    // The property "all" does not change it.
    NotInAll = 1 << 1,

    // A key frame cannot contain it.
    NotInKeyframes = 1 << 2,

    // The rule "@position-try" can contain it.
    InPositionTry = 1 << 3,

    // The initial value depends on the text color.
    CurrentColor = 1 << 4,

    // The pseudo-elements that support the property. All others support every property.
    FirstLetter = 1 << 5,
    FirstLine = 1 << 6,
    Marker = 1 << 7,
    Cue = 1 << 8,
    Highlight = 1 << 9,

    // The rule "@page" can contain it.
    Page = 1 << 10,
}
