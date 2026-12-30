namespace HyperText.Dom.XPath;

// The kinds of nodes that a step of a path can search.
internal enum XPathNodeTestKind
{
    AnyNode,
    Text,
    Comment,
    Instruction,
    Name,
}
