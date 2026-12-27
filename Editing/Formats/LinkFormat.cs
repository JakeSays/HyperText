using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Editing.Content;

namespace Std.Html.Editing.Formats;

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

    public override bool IsSetBy(ContentTree tree, Element element)
    {
        return element is AnchorElement && element.HasAttribute(HtmlAttribute.Href);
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
