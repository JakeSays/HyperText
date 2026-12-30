using System;

namespace HyperText.Dom.XPath;

// What a step of a path searches: nodes of a kind, or elements and attributes with a name.
internal sealed class XPathNodeTest
{
    private readonly XPathNodeTestKind _kind;

    // Null for any name. For a processing instruction, this is its target.
    private readonly string? _localName;

    // The address is null outside of every namespace. If the prefix is missing, the kind of document determines which elements
    // fit.
    private readonly bool _hasPrefix;
    private readonly string? _namespaceAddress;

    // The shared object for the name in HTML, or null if HTML does not define it.
    private readonly ElementName? _htmlName;

    public static XPathNodeTest AnyNode { get; } = new(XPathNodeTestKind.AnyNode, null);

    public bool IsAnyNode => _kind is XPathNodeTestKind.AnyNode;

    // Whether at most one attribute of an element fits.
    public bool IsSingleName => _kind is XPathNodeTestKind.Name && _localName is not null;

    public XPathNodeTest(XPathNodeTestKind kind, string? target)
    {
        _kind = kind;
        _localName = target;
    }

    public XPathNodeTest(string? localName, bool hasPrefix, string? namespaceAddress)
    {
        _kind = XPathNodeTestKind.Name;
        _localName = localName;
        _hasPrefix = hasPrefix;
        _namespaceAddress = namespaceAddress;
        _htmlName = localName is null
            ? null
            : HtmlElementNames.Find(AsciiLetters.ToLower(localName));
    }

    // For every axis except for the one of attributes.
    public bool Matches(Node node)
    {
        switch (_kind)
        {
            case XPathNodeTestKind.AnyNode:
                // XPath does not know doctypes.
                return node is not DocumentType;
            case XPathNodeTestKind.Text:
                return node is Text;
            case XPathNodeTestKind.Comment:
                return node is Comment;
            case XPathNodeTestKind.Instruction:
                return node is ProcessingInstruction instruction && (_localName is null || instruction.Target == _localName);
            case XPathNodeTestKind.Name:
                return node is Element element && MatchesName(element);
            default:
                throw new InvalidOperationException("The kind of the test is unknown.");
        }
    }

    // For the axis of attributes. Declarations of namespaces are not attributes in XPath.
    public bool MatchesAttribute(Element element, AttributeName name)
    {
        if (name.Namespace is MarkupNamespace.Xmlns || _kind is not (XPathNodeTestKind.AnyNode or XPathNodeTestKind.Name))
        {
            return false;
        }

        if (_localName is null)
        {
            return !_hasPrefix || name.NamespaceAddress == _namespaceAddress;
        }

        if (name.NamespaceAddress != _namespaceAddress)
        {
            return false;
        }

        // In HTML, the letters of an attribute can be uppercase or lowercase.
        var isHtml = !_hasPrefix && element.Name.Namespace is MarkupNamespace.Html && !element.Document.IsXml;
        return isHtml
            ? AsciiLetters.AreEqualIgnoringCase(name.LocalName, _localName)
            : name.LocalName == _localName;
    }

    private bool MatchesName(Element element)
    {
        var name = element.Name;
        if (_localName is null)
        {
            return !_hasPrefix || name.NamespaceAddress == _namespaceAddress;
        }

        if (element.Document.IsXml)
        {
            return name.LocalName == _localName && name.NamespaceAddress == _namespaceAddress;
        }

        if (name.Namespace is not MarkupNamespace.Html)
        {
            return _hasPrefix && name.LocalName == _localName && name.NamespaceAddress == _namespaceAddress;
        }

        if (_hasPrefix && _namespaceAddress is not NamespaceAddresses.Html)
        {
            return false;
        }

        return ReferenceEquals(name, _htmlName) || (!name.IsKnown && AsciiLetters.AreEqualIgnoringCase(name.LocalName, _localName));
    }
}
