using HyperText.Dom.CustomElements;

namespace HyperText.Dom.Elements;

public sealed partial class TemplateElement
{
    /// <summary>The nodes between the start and end tags.</summary>
    public DocumentFragment Contents { get; }

    // Until the end tag of a template that creates a shadow root or replaces other nodes, its
    // content goes here.
    internal ContainerNode? ParserTarget { get; set; }

    // The content goes in front of this node of the target, or to the end if this is null.
    internal Node? ParserTargetEnd { get; set; }

    // The contents do not have a registry until they are copied to another place.
    internal override RegistryAssignment ChildRegistry => default;

    internal TemplateElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
        Contents = new DocumentFragment(document, this)
        {
            BelongsToTemplate = true,
        };
    }
}
