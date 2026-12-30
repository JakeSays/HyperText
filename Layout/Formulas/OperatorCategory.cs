namespace HyperText.Layout.Formulas;

// Operators with the same properties. The letters are those of the standard "MathML Core".
internal enum OperatorCategory
{
    // The operator is not in the dictionary.
    None,

    // The operator is there, but it has the usual properties.
    Usual,

    // Arrows and similar signs
    A,

    // Signs for addition
    B,

    // Signs for multiplication
    C,

    // Signs that belong to their neighbor
    DEK,

    // Parentheses
    FG,

    // Integrals
    H,

    // Signs above or below other parts
    I,

    // Sums and products
    J,

    // Signs for derivatives and roots
    L,

    // Commas
    M,
}
