using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Parsing;

// The place in the tree for a new or moved node.
internal readonly struct InsertionLocation
{
    public ContainerNode Parent { get; }

    // Null for a place after the last child.
    public Node? NextSibling { get; }

    public InsertionLocation(ContainerNode parent, Node? nextSibling)
    {
        // What the markup puts into a template belongs into its contents, which are a separate
        // fragment. A template with a target adds its content to other parts of the tree instead.
        if (parent is TemplateElement template)
        {
            Parent = template.ParserTarget ?? template.Contents;
            NextSibling = template.ParserTargetEnd?.Parent == Parent
                ? template.ParserTargetEnd
                : null;
            return;
        }

        Parent = parent;
        NextSibling = nextSibling;
    }
}
