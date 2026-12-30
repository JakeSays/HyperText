namespace HyperText.Layout.Lists;

internal enum ListMarkerKind
{
    // A number, or a text of the style sheet
    Text,

    // A disc, circle or square, which does not need a font
    Symbol,

    // The triangle of the element "summary"
    Disclosure,
    Image,

    // The property "content" of the marker
    Content,
}
