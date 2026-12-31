using System;
using System.Collections.Immutable;

namespace HyperText.Dom;

// The live collections and the searches of the DOM Standard.
public abstract partial class ContainerNode
{
    private const string AnyName = "*";

    /// <summary>A live collection of the children that are elements.</summary>
    public ElementCollection ChildElements => CollectionCache.GetCollection(
        this,
        new CollectionKey(CollectionKind.ChildElements),
        () => new ElementCollection(new ChildSequence(this, node => node is Element)));

    /// <summary>The number of children that are elements.</summary>
    public int ChildElementCount
    {
        get
        {
            var count = 0;
            for (var element = FirstElementChild; element is not null; element = element.NextElementSibling)
            {
                count++;
            }

            return count;
        }
    }

    /// <summary>Finds all elements below this node with the same tag.</summary>
    /// <param name="qualifiedName">
    /// The name with its prefix, or <c>*</c> for all elements. An HTML document ignores the case
    /// for HTML elements.
    /// </param>
    /// <returns>A live collection in document order.</returns>
    public ElementCollection FindElementsByTagName(string qualifiedName)
    {
        return CollectionCache.GetCollection(this, new CollectionKey(CollectionKind.TagName, qualifiedName), () =>
        {
            var isIncluded = CreateTagNameTest(qualifiedName);
            return new ElementCollection(new DescendantSequence(this, isIncluded));
        });
    }

    /// <summary>Finds all elements below this node with the same name in a namespace.</summary>
    /// <param name="namespaceUri">
    /// The URI of the namespace, null for none, or <c>*</c> for any.
    /// </param>
    /// <param name="localName">
    /// The unprefixed name, or <c>*</c> for all. Upper and lower case are different.
    /// </param>
    /// <returns>A live collection in document order.</returns>
    public ElementCollection FindElementsByTagNameWithNamespace(string? namespaceUri, string localName)
    {
        var uri = namespaceUri is ""
            ? null
            : namespaceUri;
        return CollectionCache.GetCollection(this, new CollectionKey(CollectionKind.NamespaceAndName, localName, uri), () =>
        {
            return new ElementCollection(new DescendantSequence(this, element =>
                (uri is AnyName || element.Name.NamespaceUri == uri) && (localName is AnyName || element.Name.LocalName == localName)));
        });
    }

    /// <summary>Finds all elements below this node that have certain classes.</summary>
    /// <param name="classNames">
    /// One or more classes, separated by white space. An element needs all of them. A document in
    /// quirks mode ignores the case.
    /// </param>
    /// <returns>A live collection in document order.</returns>
    public ElementCollection FindElementsByClassName(string classNames)
    {
        return CollectionCache.GetCollection(this, new CollectionKey(CollectionKind.ClassName, classNames), () =>
        {
            var classes = TokenList.Parse(classNames);
            return new ElementCollection(new DescendantSequence(this, element => HasClasses(element, classes)));
        });
    }

    // The search in a document or a shadow tree uses an index.
    internal Element? FindById(string id)
    {
        if (!IsTreeScope)
        {
            return FindDescendantById(id);
        }

        if (IdIndex is null)
        {
            IdIndex = new ElementIdIndex(this);
            Document.HasIdIndexes = true;
        }

        return IdIndex.Find(id);
    }

    private static bool HasClasses(Element element, ImmutableArray<string> classes)
    {
        if (classes.IsEmpty)
        {
            return false;
        }

        var ignoresCase = element.Document.Mode is DocumentMode.Quirks;
        foreach (var name in classes)
        {
            if (!HasClass(element, name, ignoresCase))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasClass(Element element, string name, bool ignoresCase)
    {
        foreach (var item in element.Attributes.Classes)
        {
            if (item == name || (ignoresCase && AsciiLetters.AreEqualIgnoringCase(item, name)))
            {
                return true;
            }
        }

        return false;
    }

    private Func<Element, bool> CreateTagNameTest(string qualifiedName)
    {
        if (qualifiedName is AnyName)
        {
            return _ => true;
        }

        var lowercaseName = AsciiLetters.ToLower(qualifiedName);
        return element =>
        {
            var name = element.Name;
            var expectedName = name.Namespace is MarkupNamespace.Html && !element.Document.IsXml
                ? lowercaseName
                : qualifiedName;
            return name.QualifiedName == expectedName;
        };
    }
}
