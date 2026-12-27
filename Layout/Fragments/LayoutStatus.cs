namespace Std.Html.Layout.Fragments;

internal enum LayoutStatus : byte
{
    Success,

    // The layout found the position of the box in its formatting context, and it differs from the assumption. Everything that
    // relied on the assumption has to run again.
    BlockOffsetResolved,
}
