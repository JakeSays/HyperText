using System;

namespace HyperText.Css.Properties;

// How a value has to look that is only kept as text.
[Flags]
internal enum CssUnparsedOptions : byte
{
    None = 0,

    // The value has to contain a function such as "var()".
    RequiresReference = 1,

    // A block with braces has to be the whole value. This applies to all properties except custom
    // ones.
    IsRestricted = 1 << 1,

    AllowsImportant = 1 << 2,
}
