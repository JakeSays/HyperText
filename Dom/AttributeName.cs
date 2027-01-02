using System;

namespace HyperText.Dom;

/// <summary>
/// The name of an attribute. <see cref="Document.GetAttributeName(ReadOnlySpan{char})" /> creates
/// or finds it.
/// </summary>
public sealed class AttributeName : IEquatable<AttributeName>
{
    /// <summary>
    /// The namespace, which is <see cref="MarkupNamespace.None" /> except for a few attributes of
    /// SVG and MathML.
    /// </summary>
    public MarkupNamespace Namespace { get; }

    /// <summary>The URI of the namespace, or null for an ordinary attribute.</summary>
    public string? NamespaceUri { get; }

    /// <summary>The part before the colon, or null for a name outside a namespace.</summary>
    public string? Prefix { get; }

    /// <summary>The name, or its part after the prefix.</summary>
    public string LocalName { get; }

    /// <summary>The form that appears in markup, such as "xlink:href".</summary>
    public string QualifiedName { get; }

    /// <summary>
    /// The enum value of the attribute, or <see cref="HtmlAttribute.Unknown" /> if HTML does not
    /// define it.
    /// </summary>
    public HtmlAttribute Attribute { get; }

    internal bool IsKnown { get; }

    internal AttributeName(string localName, HtmlAttribute attribute)
    {
        LocalName = localName;
        QualifiedName = localName;
        Attribute = attribute;
        IsKnown = true;
    }

    internal AttributeName(MarkupNamespace markupNamespace, string? prefix, string localName)
    {
        Namespace = markupNamespace;
        NamespaceUri = NamespaceUris.GetUri(markupNamespace);
        Prefix = prefix;
        LocalName = localName;
        QualifiedName = prefix is null
            ? localName
            : $"{prefix}:{localName}";
    }

    internal AttributeName(QualifiedName name)
    {
        Namespace = NamespaceUris.FindNamespace(name.NamespaceUri);
        NamespaceUri = name.NamespaceUri;
        Prefix = name.Prefix;
        LocalName = name.LocalName;
        QualifiedName = name.Prefix is null
            ? name.LocalName
            : $"{name.Prefix}:{name.LocalName}";
    }

    internal AttributeName(string localName)
    {
        LocalName = localName;
        QualifiedName = localName;
    }

    /// <summary>
    /// Creates a name that does not belong to a document, for example for a sanitizer.
    /// </summary>
    /// <param name="markupNamespace">
    /// The namespace, which is <see cref="MarkupNamespace.None" /> for an ordinary attribute.
    /// </param>
    /// <param name="localName">
    /// The part of the name after a prefix. Upper and lower case are different.
    /// </param>
    /// <returns>The name object, which is equal to the one of any document.</returns>
    public static AttributeName Create(MarkupNamespace markupNamespace, string localName)
    {
        if (markupNamespace is MarkupNamespace.None)
        {
            return HtmlAttributeNames.Find(localName) ?? new AttributeName(localName);
        }

        return new AttributeName(markupNamespace, GetUsualPrefix(markupNamespace, localName), localName);
    }

    /// <summary>Returns the name of an attribute that HTML defines.</summary>
    /// <param name="attribute">Any value except <see cref="HtmlAttribute.Unknown" />.</param>
    /// <returns>The name object, which all documents share.</returns>
    public static AttributeName Create(HtmlAttribute attribute)
    {
        return HtmlAttributeNames.GetAttributeName(attribute);
    }

    /// <summary>Creates a name in any namespace that does not belong to a document.</summary>
    /// <param name="namespaceUri">
    /// The URI of the namespace, or null for an ordinary attribute.
    /// </param>
    /// <param name="qualifiedName">The name with its prefix, if it has one.</param>
    /// <returns>The name object, which is equal to the one of any document.</returns>
    /// <exception cref="DomException">
    /// The name is not valid or does not fit the namespace.
    /// </exception>
    public static AttributeName Create(string? namespaceUri, string qualifiedName)
    {
        var name = Dom.QualifiedName.Parse(namespaceUri, qualifiedName, false);
        return Create(name);
    }

    internal static AttributeName Create(QualifiedName name)
    {
        var known = name.NamespaceUri is null
            ? HtmlAttributeNames.Find(name.LocalName)
            : null;
        return known ?? new AttributeName(name);
    }

    /// <summary>Compares the namespace and the name. A different prefix does not matter.</summary>
    /// <param name="other">The name to compare with, which can come from another document.</param>
    /// <returns>True if both are equal.</returns>
    public bool Equals(AttributeName? other)
    {
        if (ReferenceEquals(this, other))
        {
            return true;
        }

        // Each known name is a single object. Only unknown ones exist once per document.
        if (other is null || IsKnown || other.IsKnown)
        {
            return false;
        }

        return Namespace == other.Namespace && LocalName == other.LocalName && NamespaceUri == other.NamespaceUri;
    }

    /// <summary>Compares the namespace and the name.</summary>
    /// <param name="other">The object to compare with.</param>
    /// <returns>True if the object is an equal <see cref="AttributeName" />.</returns>
    public override bool Equals(object? other)
    {
        return Equals(other as AttributeName);
    }

    /// <summary>Computes a hash code from the namespace and the name.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(Namespace, LocalName);
    }

    /// <summary>Returns the form that appears in markup.</summary>
    /// <returns>The value of <see cref="QualifiedName" />.</returns>
    public override string ToString()
    {
        return QualifiedName;
    }

    private static string? GetUsualPrefix(MarkupNamespace markupNamespace, string localName)
    {
        switch (markupNamespace)
        {
            case MarkupNamespace.XLink:
                return "xlink";
            case MarkupNamespace.Xml:
                return "xml";
            case MarkupNamespace.Xmlns:
                // The attribute that declares the default namespace consists of the prefix alone.
                return localName is "xmlns"
                    ? null
                    : "xmlns";
            case MarkupNamespace.None:
            case MarkupNamespace.Html:
            case MarkupNamespace.Svg:
            case MarkupNamespace.MathMl:
            case MarkupNamespace.Other:
                return null;
            default:
                throw new ArgumentOutOfRangeException(nameof(markupNamespace), markupNamespace, "The namespace is not defined.");
        }
    }
}
