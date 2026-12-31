namespace HyperText.Style.Anchors;

// How the direction follows from the words of a group
internal enum AreaWordKind : byte
{
    // Horizontal and vertical, such as "left" or "y-start"
    Physical,

    // Along the lines and across them, such as "inline-start"
    Logical,

    // The meaning depends on the other word or on the place in the value, for example with "start".
    General,
}
