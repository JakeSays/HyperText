using System;

namespace HyperText.Dom;

/// <summary>
/// The name of an element.
/// <see cref="Document.GetElementName(MarkupNamespace, ReadOnlySpan{char})" /> creates or finds it.
/// </summary>
public sealed class ElementName : IEquatable<ElementName>
{
    /// <summary>
    /// The namespace. The HTML parser only creates elements of HTML, SVG and MathML.
    /// </summary>
    public MarkupNamespace Namespace { get; }

    /// <summary>The URI of the namespace, or null for an element outside any.</summary>
    public string? NamespaceUri { get; }

    /// <summary>
    /// The part before the colon, or null. Only code and XML documents create such names.
    /// </summary>
    public string? Prefix { get; }

    /// <summary>The name in the tree, which is lowercase for HTML.</summary>
    public string LocalName { get; }

    /// <summary>The name with its prefix, such as "svg:circle".</summary>
    public string QualifiedName { get; }

    /// <summary>
    /// The enum value of the tag, or <see cref="HtmlTag.Unknown" /> if HTML does not define it.
    /// </summary>
    /// <remarks>
    /// The value is also unknown for SVG and MathML, so that a switch on the tag never mistakes an
    /// SVG title for an HTML one.
    /// </remarks>
    public HtmlTag Tag { get; }

    internal bool IsKnown { get; }

    internal ElementName(MarkupNamespace markupNamespace, string localName, HtmlTag tag)
    {
        Namespace = markupNamespace;
        NamespaceUri = NamespaceUris.GetUri(markupNamespace);
        LocalName = localName;
        QualifiedName = localName;
        Tag = tag;
        IsKnown = true;
    }

    internal ElementName(MarkupNamespace markupNamespace, string localName)
    {
        Namespace = markupNamespace;
        NamespaceUri = NamespaceUris.GetUri(markupNamespace);
        LocalName = localName;
        QualifiedName = localName;
    }

    internal ElementName(QualifiedName name)
    {
        Namespace = NamespaceUris.FindNamespace(name.NamespaceUri);
        NamespaceUri = name.NamespaceUri;
        Prefix = name.Prefix;
        LocalName = name.LocalName;
        QualifiedName = name.Prefix is null
            ? name.LocalName
            : $"{name.Prefix}:{name.LocalName}";
        // A prefix does not change what the element is.
        Tag = FindKnown(Namespace, LocalName)?.Tag ?? HtmlTag.Unknown;
    }

    /// <summary>
    /// Creates a name that does not belong to a document, for example for a sanitizer.
    /// </summary>
    /// <param name="markupNamespace">HTML, SVG or MathML.</param>
    /// <param name="localName">
    /// The name. Upper and lower case are different, and HTML uses lowercase letters.
    /// </param>
    /// <returns>The name object, which is equal to the one of any document.</returns>
    public static ElementName Create(MarkupNamespace markupNamespace, string localName)
    {
        return FindKnown(markupNamespace, localName) ?? new ElementName(markupNamespace, localName);
    }

    /// <summary>Returns the name of an HTML element.</summary>
    /// <param name="tag">Any value except <see cref="HtmlTag.Unknown" />.</param>
    /// <returns>The name object, which all documents share.</returns>
    public static ElementName Create(HtmlTag tag)
    {
        return HtmlElementNames.GetElementName(tag);
    }

    /// <summary>Creates a name in any namespace that does not belong to a document.</summary>
    /// <param name="namespaceUri">
    /// The URI of the namespace, or null for a name outside any.
    /// </param>
    /// <param name="qualifiedName">The name with its prefix, if it has one.</param>
    /// <returns>The name object, which is equal to the one of any document.</returns>
    /// <exception cref="DomException">
    /// The name is not valid or does not fit the namespace.
    /// </exception>
    public static ElementName Create(string? namespaceUri, string qualifiedName)
    {
        var name = Dom.QualifiedName.Parse(namespaceUri, qualifiedName, true);
        return Create(name);
    }

    internal static ElementName Create(QualifiedName name)
    {
        var known = name.Prefix is null
            ? FindKnown(NamespaceUris.FindNamespace(name.NamespaceUri), name.LocalName)
            : null;
        return known ?? new ElementName(name);
    }

    internal static ElementName? FindKnown(MarkupNamespace markupNamespace, ReadOnlySpan<char> localName)
    {
        switch (markupNamespace)
        {
            case MarkupNamespace.Html:
                return HtmlElementNames.Find(localName);
            case MarkupNamespace.Svg:
                return SvgElementNames.Find(localName);
            case MarkupNamespace.MathMl:
                return MathMlElementNames.Find(localName);
            case MarkupNamespace.None:
            case MarkupNamespace.XLink:
            case MarkupNamespace.Xml:
            case MarkupNamespace.Xmlns:
            case MarkupNamespace.Other:
                return null;
            default:
                throw new ArgumentOutOfRangeException(nameof(markupNamespace), markupNamespace, "The namespace is not defined.");
        }
    }

    /// <summary>Compares the namespace and the name. A different prefix does not matter.</summary>
    /// <param name="other">The name to compare with, which can come from another document.</param>
    /// <returns>True if both are equal.</returns>
    public bool Equals(ElementName? other)
    {
        if (ReferenceEquals(this, other))
        {
            return true;
        }

        // Each known name is a single object, except for one that has a prefix.
        if (other is null || (IsKnown && other.IsKnown))
        {
            return false;
        }

        return Namespace == other.Namespace && LocalName == other.LocalName && NamespaceUri == other.NamespaceUri;
    }

    /// <summary>Compares the namespace and the name.</summary>
    /// <param name="other">The object to compare with.</param>
    /// <returns>True if the object is an equal <see cref="ElementName" />.</returns>
    public override bool Equals(object? other)
    {
        return Equals(other as ElementName);
    }

    /// <summary>Computes a hash code from the namespace and the name.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(Namespace, LocalName);
    }

    /// <summary>Returns the name with its prefix.</summary>
    /// <returns>The value of <see cref="QualifiedName" />.</returns>
    public override string ToString()
    {
        return QualifiedName;
    }
}
