namespace HyperText.Dom;

// Namespace declarations, such as xmlns:svg="…", only have a meaning in XML. The HTML parser ignores them.
public abstract partial class Node
{
    private const string XmlPrefix = "xml";
    private const string XmlnsPrefix = "xmlns";

    // The element whose declarations count for this node.
    private Element? DeclaringElement => this switch
    {
        Element element => element,
        Document document => document.DocumentElement,
        AttributeNode attribute => attribute.OwnerElement,
        DocumentType or DocumentFragment => null,
        _ => ParentElement,
    };

    /// <summary>Finds a prefix for a namespace.</summary>
    /// <param name="namespaceAddress">The address of the namespace, or null.</param>
    /// <returns>The prefix from the closest declaration, or null if there is none.</returns>
    public string? LookupPrefix(string? namespaceAddress)
    {
        if (string.IsNullOrEmpty(namespaceAddress))
        {
            return null;
        }

        for (var element = DeclaringElement; element is not null; element = element.ParentElement)
        {
            if (element.Name.NamespaceAddress == namespaceAddress && element.Name.Prefix is not null)
            {
                return element.Name.Prefix;
            }

            foreach (var attribute in element.Attributes.Entries)
            {
                if (attribute.Name.Prefix is XmlnsPrefix && attribute.Value == namespaceAddress)
                {
                    return attribute.Name.LocalName;
                }
            }
        }

        return null;
    }

    /// <summary>Finds the namespace that a prefix stands for.</summary>
    /// <param name="prefix">The prefix, or null for the default namespace.</param>
    /// <returns>The address from the closest declaration, or null if there is none.</returns>
    public string? LookupNamespace(string? prefix)
    {
        var searchedPrefix = prefix is ""
            ? null
            : prefix;
        for (var element = DeclaringElement; element is not null; element = element.ParentElement)
        {
            if (searchedPrefix is XmlPrefix)
            {
                return NamespaceAddresses.Xml;
            }

            if (searchedPrefix is XmlnsPrefix)
            {
                return NamespaceAddresses.Xmlns;
            }

            if (element.Name.NamespaceAddress is not null && element.Name.Prefix == searchedPrefix)
            {
                return element.Name.NamespaceAddress;
            }

            if (FindDeclaration(element, searchedPrefix) is { } address)
            {
                return address is ""
                    ? null
                    : address;
            }
        }

        return null;
    }

    /// <summary>Checks which namespace an unprefixed name belongs to.</summary>
    /// <param name="namespaceAddress">The address of the namespace, or null.</param>
    /// <returns>True if this is the default namespace.</returns>
    public bool IsDefaultNamespace(string? namespaceAddress)
    {
        var searchedAddress = namespaceAddress is ""
            ? null
            : namespaceAddress;
        return LookupNamespace(null) == searchedAddress;
    }

    private static string? FindDeclaration(Element element, string? prefix)
    {
        foreach (var attribute in element.Attributes.Entries)
        {
            var name = attribute.Name;
            var isDeclaration = prefix is null
                ? name.Prefix is null && name.LocalName is XmlnsPrefix
                : name.Prefix is XmlnsPrefix && name.LocalName == prefix;
            if (isDeclaration && name.Namespace is MarkupNamespace.Xmlns)
            {
                return attribute.Value;
            }
        }

        return null;
    }
}
