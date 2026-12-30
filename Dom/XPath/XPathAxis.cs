namespace HyperText.Dom.XPath;

// Where a step of a path searches, seen from the context node.
internal enum XPathAxis
{
    Ancestor,
    AncestorOrSelf,
    Attribute,
    Child,
    Descendant,
    DescendantOrSelf,
    Following,
    FollowingSibling,
    Namespace,
    Parent,
    Preceding,
    PrecedingSibling,
    Self,
}
