namespace HyperText.Layout.Boxes;

internal enum LayoutBoxKind
{
    // A box with other blocks or with lines
    Block,
    Flex,
    Grid,
    Table,
    TableCaption,
    TableColumnGroup,
    TableColumn,
    TableSection,
    TableRow,
    TableCell,

    // The number or bullet of a list item, if it is outside of the text
    ListMarker,

    // An image, or something else whose content does not come from the document
    Replaced,
}
