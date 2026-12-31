using System;

namespace HyperText.Style.Containers;

// What the conditions of an "@container" rule depend on. This decides which elements can be the
// container.
[Flags]
internal enum ContainerFeatures
{
    None = 0,
    Width = 1 << 0,
    Height = 1 << 1,
    InlineSize = 1 << 2,
    BlockSize = 1 << 3,

    // The custom properties, which every element has
    Style = 1 << 4,
    ScrollState = 1 << 5,
    Anchored = 1 << 6,

    // A condition from the future. Such a rule never applies.
    Unknown = 1 << 7,
    Size = Width | Height | InlineSize | BlockSize,
}
