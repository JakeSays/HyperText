using System;

namespace HyperText.Css.Conditions;

// Where a feature is possible.
[Flags]
internal enum CssFeatureScopes : byte
{
    None = 0,
    Media = 1,

    // The size of a container.
    Size = 1 << 1,

    // The function "scroll-state()" of a container.
    ScrollState = 1 << 2,

    // The function "anchored()" of a container.
    Anchored = 1 << 3,
}
