namespace HyperText.Dom;

// A name such as "svg:circle", split at the colon and checked against its namespace.
internal readonly struct QualifiedName
{
    private const string XmlPrefix = "xml";
    private const string XmlnsPrefix = "xmlns";

    public string? NamespaceAddress { get; }

    public string? Prefix { get; }

    public string LocalName { get; }

    private QualifiedName(string? namespaceAddress, string? prefix, string localName)
    {
        NamespaceAddress = namespaceAddress;
        Prefix = prefix;
        LocalName = localName;
    }

    // For the parser. A colon does not mean a prefix there, and code cannot use some of the characters.
    public static QualifiedName CreateUnchecked(string? namespaceAddress, string localName)
    {
        return new QualifiedName(namespaceAddress, null, localName);
    }

    // For the XML parser, which has checked the name already.
    public static QualifiedName CreateUnchecked(string? namespaceAddress, string? prefix, string localName)
    {
        return new QualifiedName(namespaceAddress, prefix, localName);
    }

    // The standard calls this "validate and extract". It throws if the name and the address do not fit together.
    public static QualifiedName Parse(string? namespaceAddress, string name, bool isElement)
    {
        var address = namespaceAddress is ""
            ? null
            : namespaceAddress;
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
        var fits = (prefix is null || address is not null)
            && (prefix is not XmlPrefix || address is NamespaceAddresses.Xml)
            && isDeclaration == (address is NamespaceAddresses.Xmlns);
        if (!fits)
        {
            throw new DomException(DomErrorKind.Namespace, $"The name '{name}' does not fit the namespace '{address}'.");
        }

        return new QualifiedName(address, prefix, localName);
    }
}
