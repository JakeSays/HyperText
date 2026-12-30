using HyperText.Dom;

namespace HyperText.Parsing;

// One entry of the open element stack.
internal struct OpenElement
{
    // An element, or the fragment that is the root in fragment parsing.
    public ContainerNode Node { get; }

    // A copy of the name of the element, so that searches do not have to load every element. It is null for the root of
    // a fragment.
    public ElementName? Name { get; }

    // Unknown for the root of a fragment, as for SVG and MathML.
    public HtmlTag Tag { get; }

    public ElementTraits Traits { get; }

    // Whether this entry is a <p> or has one below it in button scope. Most start tags need this.
    public bool HasParagraphInButtonScope { get; set; }

    // Whether the sanitizer replaces the element with its content.
    public bool IsReplaced { get; }

    // Whether the content of a replaced element goes to the place where the element would be. Otherwise it goes into the
    // next entry below.
    public bool HasReplacedLocation { get; set; }

    // The index of the entry that decides where the content goes. This is the entry itself, or another one below it for a
    // replaced element.
    public int ContentIndex { get; set; }

    public OpenElement(Element element, bool isReplaced)
    {
        Node = element;
        Name = element.Name;
        Tag = element.Tag;
        Traits = ElementTraitTable.GetTraits(element);
        IsReplaced = isReplaced;
    }

    public OpenElement(DocumentFragment root)
    {
        Node = root;
        Traits = ElementTraitTable.FragmentRoot;
    }

    public readonly bool Has(ElementTraits traits)
    {
        return (Traits & traits) is not ElementTraits.None;
    }
}
