using System.Collections.Immutable;

namespace HyperText.Dom;

/// <summary>All elements of a document. Old scripts use it as <c>document.all</c>.</summary>
public sealed class AllElementCollection : ElementCollection
{
    internal AllElementCollection(LiveSequence elements)
        : base(elements)
    {
    }

    /// <summary>Finds all elements with an id or a name.</summary>
    /// <param name="name">
    /// The value of the <c>id</c> attribute, or of the <c>name</c> attribute of the elements that
    /// old browsers looked at.
    /// </param>
    /// <returns>The elements at this moment, in document order.</returns>
    public ImmutableArray<Element> FindAllByName(string name)
    {
        var elements = ImmutableArray.CreateBuilder<Element>();
        foreach (var element in this)
        {
            if (element.Attributes.Id == name || (HasName(element, name) && IsNamed(element)))
            {
                elements.Add(element);
            }
        }

        return elements.DrainToImmutable();
    }

    private static bool IsNamed(Element element)
    {
        return element.Tag is HtmlTag.A or HtmlTag.Button or HtmlTag.Embed or HtmlTag.Form or HtmlTag.Frame or HtmlTag.Frameset or HtmlTag.Iframe
            or HtmlTag.Img or HtmlTag.Input or HtmlTag.Map or HtmlTag.Meta or HtmlTag.Object or HtmlTag.Select or HtmlTag.Textarea;
    }
}
