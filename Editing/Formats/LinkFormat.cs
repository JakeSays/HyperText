using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Content;

namespace HyperText.Editing.Formats;

// A link, whose value is its address. A link cannot be inside of another one.
internal sealed class LinkFormat : CharacterFormat
{
    public static readonly LinkFormat Instance = new();

    public override bool IncludesBlocks => true;

    public override bool IncludesSymbols => true;

    private LinkFormat()
    {
    }

    public override string? FindValueIn(ContentTree tree, Element container)
    {
        for (var element = container; element is not null && element != tree.Root; element = element.ParentElement)
        {
            if (element is AnchorElement && element.GetAttribute(HtmlAttribute.Href) is { } address)
            {
                return address;
            }
        }

        return null;
    }

    // This includes the target of a link, because a link cannot be inside of it either.
    public override bool IsSetBy(ContentTree tree, Element element)
    {
        return element is AnchorElement;
    }

    public override bool IsPurpose(Element element)
    {
        return element is AnchorElement;
    }

    public override void RemoveFrom(ContentTree tree, Element element)
    {
        foreach (var attribute in (HtmlAttribute[])[HtmlAttribute.Href, HtmlAttribute.Target, HtmlAttribute.Rel, HtmlAttribute.Title])
        {
            element.RemoveAttribute(attribute);
        }

        // Another element replaces this one, and it can only be the target of a link with an identifier.
        if (element.GetAttribute(HtmlAttribute.Name) is { Length: > 0 } name)
        {
            element.RemoveAttribute(HtmlAttribute.Name);
            if (!element.HasAttribute(HtmlAttribute.Id))
            {
                element.SetAttribute(HtmlAttribute.Id, name);
            }
        }
    }

    public override Element? CreateWrapper(Document document, string? value)
    {
        if (value is null)
        {
            return null;
        }

        var link = document.CreateElement(HtmlTag.A);
        link.SetAttribute(HtmlAttribute.Href, value);
        return link;
    }
}
