using System;

namespace HyperText.Layout.Fragmentation;

// What is special about a page or a column for the box that is in it.
[Flags]
internal enum FragmentainerTraits : byte
{
    None = 0,

    // The box has a fixed height that fits. Then, at least some of its content has to stay with it.
    RequiresContentBeforeBreaking = 1,

    // An ancestor has "break-inside: avoid".
    IsInsideBreakAvoid = 2,

    // The columns become higher until their content is evenly distributed, so the layout has to
    // report how much space is missing.
    IsBalanced = 4,

    // An absolute box in the first layout of columns, which only measures their content
    IgnoresForcedBreaks = 8,

    // The box is in the formatting context of the column, so an element with "column-span: all" in
    // it can interrupt the columns.
    AllowsSpanners = 16,

    // Something before the box already continues in the next column.
    IsPastBreak = 32,

    // Only the margin of a floating box is before it. This margin does not disappear at the start
    // of a page.
    IsAfterMargin = 64,
}
