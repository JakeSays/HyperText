namespace Std.Html.Layout.Inline;

// How the end of an item behaves if spaces follow.
internal enum SpaceCollapse : byte
{
    // The item does not end with a space that can collapse.
    NotCollapsible,

    // The item ends with such a space, so the following ones disappear.
    Collapsible,

    // The space at the end is removed, because it would be at the end of a line.
    Collapsed,

    // The item does not count, and the one before it decides.
    Opaque,
}
