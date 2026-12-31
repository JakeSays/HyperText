namespace HyperText.Style.Values;

// What the difference between two styles makes necessary. The order is that of the effort.
internal enum StyleChange : byte
{
    None,

    // A value is different that neither the place of a box nor its look depends on, such as the
    // shape of the mouse pointer.
    Invisible,

    // The boxes stay where they are, but look different.
    Paint,

    Layout,
}
