namespace HyperText.Dom;

// The live collections that a node can have. Those with an argument, such as a tag name, exist once
// per argument.
internal enum CollectionKind
{
    ChildNodes,
    ChildElements,
    TagName,
    NamespaceAndName,
    ClassName,
    ElementName,
    All,
    Images,
    Embeds,
    Links,
    Forms,
    Scripts,
    Anchors,
    Applets,
    Areas,
    TableBodies,
    TableRows,
    TableCells,
    Fields,
    RadioNodes,
    Labels,
    Options,
    SelectedOptions,
}
