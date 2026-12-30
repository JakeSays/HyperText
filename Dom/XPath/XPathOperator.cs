namespace HyperText.Dom.XPath;

// The operators between two operands, except for the one that joins lists of nodes.
internal enum XPathOperator
{
    Or,
    And,
    Equal,
    NotEqual,
    Less,
    LessOrEqual,
    Greater,
    GreaterOrEqual,
    Add,
    Subtract,
    Multiply,
    Divide,
    Modulo,
}
