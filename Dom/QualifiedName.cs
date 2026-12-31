namespace HyperText.Dom;

// A name such as "svg:circle", split at the colon and checked against its namespace.
internal readonly struct QualifiedName
{
    private const string XmlPrefix = "xml";
    private const string XmlnsPrefix = "xmlns";

    public string? NamespaceUri { get; }

    public string? Prefix { get; }

    public string LocalName { get; }

    private QualifiedName(string? namespaceUri, string? prefix, string localName)
    {
        NamespaceUri = namespaceUri;
        Prefix = prefix;
        LocalName = localName;
    }

    // For the parser. A colon does not mean a prefix there, and code cannot use some of the
    // characters.
    public static QualifiedName CreateUnchecked(string? namespaceUri, string localName)
    {
        return new QualifiedName(namespaceUri, null, localName);
    }

    // For the XML parser, which has checked the name already.
    public static QualifiedName CreateUnchecked(string? namespaceUri, string? prefix, string localName)
    {
        return new QualifiedName(namespaceUri, prefix, localName);
    }

    // The standard calls this "validate and extract". It throws if the name and the URI do not fit
    // together.
    public static QualifiedName Parse(string? namespaceUri, string name, bool isElement)
    {
        var uri = namespaceUri is ""
            ? null
            : namespaceUri;
        var colon = name.IndexOf(':');
        var prefix = colon < 0
            ? null
            : name[..colon];
        var localName = name[(colon + 1)..];
        var isValid = isElement
            ? NameRules.IsElementLocalName(localName)
            : NameRules.IsAttributeLocalName(localName);
        if (!isValid || (prefix is not null && !NameRules.IsNamespacePrefix(prefix)))
        {
            throw new DomException(DomErrorKind.InvalidCharacter, $"The name '{name}' is not valid.");
        }

        var isDeclaration = name is XmlnsPrefix || prefix is XmlnsPrefix;
        var fits = (prefix is null || uri is not null)
            && (prefix is not XmlPrefix || uri is NamespaceUris.Xml)
            && isDeclaration == (uri is NamespaceUris.Xmlns);
        if (!fits)
        {
            throw new DomException(DomErrorKind.Namespace, $"The name '{name}' does not fit the namespace '{uri}'.");
        }

        return new QualifiedName(uri, prefix, localName);
    }
}
