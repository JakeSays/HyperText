namespace HyperText.Dom.XPath;

/// <summary>
/// What an <see cref="XPathExpression" /> stands for. This only depends on the expression, and not
/// on the tree.
/// </summary>
public enum XPathResultKind
{
    /// <summary>A truth value, for example of a comparison.</summary>
    Boolean,

    /// <summary>A number, which can also be infinite or not a number.</summary>
    Number,

    /// <summary>Text.</summary>
    Text,

    /// <summary>A list of nodes, which can be empty.</summary>
    Nodes,
}
