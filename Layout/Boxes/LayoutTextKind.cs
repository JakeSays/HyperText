namespace Std.Html.Layout.Boxes;

internal enum LayoutTextKind : byte
{
    Text,

    // The element "br"
    LineBreak,

    // The element "wbr", where a line can end within a word
    BreakOpportunity,

    // The marks of list items, which the painter draws without a font
    Disc,
    Circle,
    Square,

    // The triangle of the element "summary"
    OpenTriangle,
    ClosedTriangle,
}
