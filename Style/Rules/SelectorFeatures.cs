using System;

namespace HyperText.Style.Rules;

// What the selectors of a document depend on besides the element and its ancestors. This decides
// how much has to be styled again after a change.
[Flags]
internal enum SelectorFeatures : byte
{
    None = 0,

    // The neighbors of an element, or its position among them
    Siblings = 1,

    // Whether the element has content, as for ":empty"
    Content = 1 << 1,

    // Descendants or later neighbors, as for ":has()"
    Relatives = 1 << 2,

    Hover = 1 << 3,
    Active = 1 << 4,
    Focus = 1 << 5,

    // The properties of the surrounding container, as for "@container"
    Containers = 1 << 6,

    // Which scroll mark belongs to the visible content, as for ":target-current"
    ScrollMarks = 1 << 7,
}
