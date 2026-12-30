namespace HyperText.Style.Anchors;

// Which anchor a box uses if a function or an area does not contain a name.
internal enum DefaultAnchorKind : byte
{
    None,

    // The element that a part such as "::before" belongs to
    Element,

    // The element with the name in the property "position-anchor"
    Named,
}
