namespace HyperText.Layout.Formulas;

// What a box in a formula displays.
internal enum FormulaKind
{
    // Several parts beside each other
    Row,

    // The same for elements such as "annotation", which do not count as a group. An operator in
    // them is never one for the parts around the element.
    OtherRow,

    // A text such as a name or a number
    Token,

    // The element "mtext", which separates other parts like a space
    Text,
    Operator,
    Space,
    Fraction,
    SquareRoot,

    // A root with an index
    Root,

    // A row with another size or place
    Padded,
    Subscript,
    Superscript,
    SubscriptAndSuperscript,

    // Any number of pairs before and after the base
    Multiscripts,
    Underscript,
    Overscript,
    UnderscriptAndOverscript,
}
