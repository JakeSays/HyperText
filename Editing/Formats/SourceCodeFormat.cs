using System.Collections.Immutable;
using HyperText.Dom;
using HyperText.Editing.Content;

namespace HyperText.Editing.Formats;

// The elements for source code and the like, which have a font of their own. There is only a
// command to remove them. The value is the name of the element.
internal sealed class SourceCodeFormat : CharacterFormat
{
    public static readonly SourceCodeFormat Instance = new();

    private static readonly ImmutableArray<HtmlTag> Tags = [HtmlTag.Code, HtmlTag.Kbd, HtmlTag.Samp, HtmlTag.Tt];

    private SourceCodeFormat()
    {
    }

    public override string? FindValueIn(ContentTree tree, Element container)
    {
        for (var element = container; element is not null && element != tree.Root; element = element.ParentElement)
        {
            if (IsPurpose(element))
            {
                return element.Name.LocalName;
            }
        }

        return null;
    }

    public override bool IsSetBy(ContentTree tree, Element element)
    {
        return IsPurpose(element);
    }

    public override bool IsPurpose(Element element)
    {
        return Tags.Contains(element.Tag);
    }

    public override void RemoveFrom(ContentTree tree, Element element)
    {
        // The name of the element is all that matters.
    }

    public override Element? CreateWrapper(Document document, string? value)
    {
        return value is null
            ? null
            : document.CreateElement(value);
    }
}
