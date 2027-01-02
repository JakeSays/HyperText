using System;

namespace HyperText.Style.Selectors;

// How the styles of elements depend on the other children of their parent. This decides which of
// them need new styles after a change of one child.
[Flags]
internal enum SiblingDependencies : byte
{
    None = 0,

    // The element directly before, as for "h1 + p"
    Previous = 1,

    // Whether the element is the first or the last one
    Ends = 1 << 1,

    // The number of other elements, as for ":nth-child(2)"
    Positions = 1 << 2,

    // The state of any other element, as for "h1 ~ p"
    Siblings = 1 << 3,
}
