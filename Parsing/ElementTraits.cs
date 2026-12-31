using System;

namespace HyperText.Parsing;

// What the parsing rules need to know about an open element. The rules search the open elements for
// almost every tag, so each of these questions has to be a single bit test.
[Flags]
internal enum ElementTraits
{
    None = 0,

    // The element is an HTML one. The root of a fragment counts as one too.
    Html = 1,

    // The "special" category of the HTML Standard. An end tag for an unknown or inline element
    // stops here.
    Special = 1 << 1,

    // A search for an open element ends at the boundary of its scope. There are six kinds of scope.
    ScopeBoundary = 1 << 2,
    ListItemScopeBoundary = 1 << 3,
    ButtonScopeBoundary = 1 << 4,
    TableScopeBoundary = 1 << 5,
    TableBodyScopeBoundary = 1 << 6,
    TableRowScopeBoundary = 1 << 7,

    // The end tag can be missing, as with <p> and <li>.
    ImpliedEndTag = 1 << 8,

    // Content that is misplaced here moves in front of the table.
    FosterParenting = 1 << 9,

    // One of <h1> to <h6>.
    Heading = 1 << 10,

    // MathML and SVG elements whose content follows the HTML rules.
    MathMlTextIntegrationPoint = 1 << 11,
    HtmlIntegrationPoint = 1 << 12,
}
