using System;

namespace HyperText.Style.Rules;

// What the selectors of a document depend on besides the element, its ancestors and their siblings.
// This decides how much has to be styled again after a change.
[Flags]
internal enum SelectorFeatures : byte
{
    None = 0,

    // Whether the element has content, as for ":empty"
    Content = 1,

    // Descendants or later neighbors, as for ":has()"
    Relatives = 1 << 1,

    Hover = 1 << 2,
    Active = 1 << 3,
    Focus = 1 << 4,

    // The properties of the surrounding container, as for "@container"
    Containers = 1 << 5,

    // Which scroll mark belongs to the visible content, as for ":target-current"
    ScrollMarks = 1 << 6,
}
