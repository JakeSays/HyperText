using System;

namespace HyperText.Dom;

// The collections of a whole document.
public sealed partial class Document
{
    /// <summary>All elements of the document.</summary>
    public AllElementCollection All => CollectionCache.GetCollection(
        this,
        new CollectionKey(CollectionKind.All),
        () => new AllElementCollection(new DescendantSequence(this, _ => true)));

    /// <summary>All images.</summary>
    public ElementCollection Images => GetCollection(CollectionKind.Images, element => element.Tag is HtmlTag.Img);

    /// <summary>All <c>embed</c> elements.</summary>
    public ElementCollection Embeds => GetCollection(CollectionKind.Embeds, element => element.Tag is HtmlTag.Embed);

    /// <summary>All links: the elements <c>a</c> and <c>area</c> that have a URI.</summary>
    public ElementCollection Links => GetCollection(
        CollectionKind.Links,
        element => element.Tag is HtmlTag.A or HtmlTag.Area && element.HasAttribute(HtmlAttribute.Href));

    /// <summary>All forms.</summary>
    public ElementCollection Forms => GetCollection(CollectionKind.Forms, element => element.Tag is HtmlTag.Form);

    /// <summary>All HTML scripts, which never run.</summary>
    public ElementCollection Scripts => GetCollection(CollectionKind.Scripts, element => element.Tag is HtmlTag.Script);

    /// <summary>All old targets of links: the <c>a</c> elements that have a name.</summary>
    public ElementCollection Anchors => GetCollection(
        CollectionKind.Anchors,
        element => element.Tag is HtmlTag.A && element.HasAttribute(HtmlAttribute.Name));

    /// <summary>Always empty, because browsers do not support applets anymore.</summary>
    public ElementCollection Applets => GetCollection(CollectionKind.Applets, _ => false);

    internal override ElementIdIndex? IdIndex { get; set; }

    // Whether the document itself or any of its shadow roots has such an index.
    internal bool HasIdIndexes { get; set; }

    /// <summary>Finds the HTML elements with a certain name.</summary>
    /// <param name="name">
    /// The value of the <c>name</c> attribute. Upper and lower case are different.
    /// </param>
    /// <returns>A live list in document order.</returns>
    public NodeList FindElementsByName(string name)
    {
        return CollectionCache.GetCollection(this, new CollectionKey(CollectionKind.ElementName, name), () =>
        {
            return new NodeList(new DescendantSequence(this, element =>
                element.Name.Namespace is MarkupNamespace.Html && element.GetAttribute(HtmlAttribute.Name) == name));
        });
    }

    private ElementCollection GetCollection(CollectionKind kind, Func<Element, bool> isIncluded)
    {
        return CollectionCache.GetCollection(this, new CollectionKey(kind), () => new ElementCollection(new DescendantSequence(this, isIncluded)));
    }
}
