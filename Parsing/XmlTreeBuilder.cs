using System;
using System.Collections.Generic;
using System.Text;
using HyperText.Dom;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Elements;

namespace HyperText.Parsing;

// Creates the nodes of an XML document or fragment, and replaces prefixes by namespaces. The reader has checked everything
// else already.
internal sealed class XmlTreeBuilder
{
    private const string DeclarationName = "xmlns";
    private const string DeclarationStart = "xmlns:";
    private const string XmlPrefix = "xml";

    private readonly Document _document;
    private readonly ContainerNode _root;
    private readonly RegistryAssignment _rootRegistry;
    private readonly XmlNamespaces _namespaces = new();
    private readonly ElementStates _states = new();
    private readonly StringBuilder _text = new();
    private readonly Stack<OpenElement> _openElements = new();
    private readonly List<ElementAttribute> _entries = [];

    // Where the next node goes.
    private ContainerNode _parent;

    public int NodeCount { get; private set; }

    public int OpenElementCount => _openElements.Count;

    public bool HasDoctype { get; private set; }

    public bool HasRootElement { get; private set; }

    public bool IsFragment => _root is DocumentFragment;

    // The first problem with a namespace since the last call of the reader. It does not stop the parser.
    public string? NamespaceError { get; private set; }

    // The tag that the next end tag has to match.
    public string OpenTagName => _openElements.Peek().TagName;

    public XmlTreeBuilder(Document document)
    {
        _document = document;
        _document.EncodingFinder = WebEncoding.Find;
        _root = document;
        _parent = document;
    }

    // The nodes will be inside of the context element, so its prefixes also count for them. The registry is for the outermost
    // elements.
    public XmlTreeBuilder(DocumentFragment fragment, Element contextElement, RegistryAssignment registry)
    {
        _document = fragment.Document;
        _document.EncodingFinder = WebEncoding.Find;
        _root = fragment;
        _parent = fragment;
        _rootRegistry = registry;
        BindContext(contextElement);
    }

    public void AddDoctype(string name, string publicId, string systemId)
    {
        HasDoctype = true;
        Append(new DocumentType(_document, name, publicId, systemId));
    }

    public void AddText(ReadOnlySpan<char> text)
    {
        _text.Append(text);
    }

    public void AddText(Rune character)
    {
        _text.Append(character);
    }

    public void AddCDataSection(string data)
    {
        Append(new CDataSection(_document, data));
    }

    public void AddComment(string data)
    {
        Append(_document.CreateComment(data));
    }

    public void AddInstruction(string target, string data)
    {
        Append(new ProcessingInstruction(_document, target, data));
    }

    public void AddElement(string tagName, List<XmlAttribute> attributes, bool isEmpty)
    {
        HasRootElement = true;
        _namespaces.BeginElement();
        BindDeclarations(attributes);

        var name = _document.GetElementName(GetElementName(tagName));
        var element = _document.CreateElement(name, CreateAttributes(attributes));
        if (element is ScriptElement script)
        {
            script.ForcesAsynchronous = false;
        }

        Append(element);
        AssignRegistry(element);
        _states.Add(element);
        if (isEmpty)
        {
            _namespaces.EndElement();
            return;
        }

        _openElements.Push(new OpenElement(tagName, _parent));
        _parent = element is TemplateElement template
            ? template.Contents
            : element;
    }

    public void EndElement()
    {
        FlushText();
        _parent = _openElements.Pop().Parent;
        _namespaces.EndElement();
    }

    public void Finish()
    {
        FlushText();
        _states.Finish();
    }

    public void ReportNamespaceError(string message)
    {
        NamespaceError ??= message;
    }

    private void Append(Node node)
    {
        FlushText();
        NodeCount++;
        _parent.AppendChildUnchecked(node);
    }

    private void FlushText()
    {
        if (_text.Length == 0)
        {
            return;
        }

        var node = _document.CreateText(_text.ToString());
        _text.Clear();
        NodeCount++;
        _parent.AppendChildUnchecked(node);
    }

    // If the attribute is missing, the element uses the same definitions of custom elements as its parent.
    private void AssignRegistry(Element element)
    {
        if (element.HasAttribute(HtmlAttribute.Customelementregistry))
        {
            element.Registry = RegistryAssignment.Missing;
            return;
        }

        var registry = _parent == _root
            ? _rootRegistry
            : _parent.ChildRegistry;
        if (registry.Source is not RegistrySource.Document)
        {
            element.Registry = registry;
        }
    }

    // From the outermost element to the innermost one. The namespace of an element itself wins over an attribute that says
    // something else.
    private void BindContext(Element contextElement)
    {
        var elements = new Stack<Element>();
        for (var element = contextElement; element is not null; element = element.ParentElement)
        {
            elements.Push(element);
        }

        while (elements.TryPop(out var element))
        {
            foreach (var attribute in element.Attributes.Entries)
            {
                if (attribute.Name is { Namespace: MarkupNamespace.Xmlns } name)
                {
                    var prefix = name.Prefix is null
                        ? ""
                        : name.LocalName;
                    _namespaces.Bind(prefix, attribute.Value);
                }
            }

            if (element.Name.NamespaceAddress is { } address)
            {
                _namespaces.Bind(element.Name.Prefix ?? "", address);
            }
        }
    }

    // A wrong declaration does not become an attribute, so that the tree can be expressed in XML again.
    private void BindDeclarations(List<XmlAttribute> attributes)
    {
        var hasErrors = false;
        foreach (var attribute in attributes)
        {
            if (FindDeclaredPrefix(attribute.Name) is not { } prefix)
            {
                continue;
            }

            if (FindDeclarationError(prefix, attribute.Value) is { } error)
            {
                ReportNamespaceError(error);
                hasErrors = true;
                continue;
            }

            _namespaces.Bind(prefix, attribute.Value);
        }

        if (hasErrors)
        {
            attributes.RemoveAll(IsWrongDeclaration);
        }
    }

    private static bool IsWrongDeclaration(XmlAttribute attribute)
    {
        return FindDeclaredPrefix(attribute.Name) is { } prefix && FindDeclarationError(prefix, attribute.Value) is not null;
    }

    // The result is empty for the default namespace, and null for any other attribute.
    private static string? FindDeclaredPrefix(string attributeName)
    {
        if (attributeName is DeclarationName)
        {
            return "";
        }

        var isDeclaration = attributeName.StartsWith(DeclarationStart, StringComparison.Ordinal) && SplitName(attributeName, out _, out _);
        return isDeclaration
            ? attributeName[DeclarationStart.Length..]
            : null;
    }

    private static string? FindDeclarationError(string prefix, string address)
    {
        if (prefix is "")
        {
            return address is NamespaceAddresses.Xml or NamespaceAddresses.Xmlns
                ? $"The address '{address}' cannot be the default namespace."
                : null;
        }

        var isXml = address is NamespaceAddresses.Xml;
        if (prefix is DeclarationName || address is NamespaceAddresses.Xmlns || isXml != prefix is XmlPrefix)
        {
            return $"The prefix '{prefix}' cannot stand for the namespace '{address}'.";
        }

        return address is ""
            ? $"The namespace of the prefix '{prefix}' is empty."
            : null;
    }

    private QualifiedName GetElementName(string tagName)
    {
        if (!SplitName(tagName, out var prefix, out var localName))
        {
            ReportNamespaceError($"The colon in the name '{tagName}' does not separate a prefix.");
        }

        var address = _namespaces.FindAddress(prefix ?? "");
        if (prefix is not null && string.IsNullOrEmpty(address))
        {
            ReportNamespaceError($"The prefix '{prefix}' of the element '{tagName}' does not have a namespace.");
            return QualifiedName.CreateUnchecked(null, tagName);
        }

        var usedAddress = address is ""
            ? null
            : address;
        return QualifiedName.CreateUnchecked(usedAddress, prefix, localName);
    }

    private AttributeSet CreateAttributes(List<XmlAttribute> attributes)
    {
        if (attributes.Count == 0)
        {
            return AttributeSet.Empty;
        }

        _entries.Clear();
        HashSet<AttributeName>? knownNames = null;
        foreach (var attribute in attributes)
        {
            var name = GetAttributeName(attribute.Name);
            if (name.NamespaceAddress is not null)
            {
                // Two prefixes can stand for the same namespace.
                knownNames ??= [];
                if (!knownNames.Add(name))
                {
                    ReportNamespaceError($"The attribute '{attribute.Name}' occurs twice with different prefixes.");
                    continue;
                }
            }

            _entries.Add(new ElementAttribute(name, _document.GetSharedString(attribute.Value)));
        }

        return _document.GetSharedAttributes([.. _entries]);
    }

    // Unlike an element, an unprefixed attribute never belongs to the default namespace.
    private AttributeName GetAttributeName(string attributeName)
    {
        if (attributeName is DeclarationName)
        {
            var declaration = QualifiedName.CreateUnchecked(NamespaceAddresses.Xmlns, DeclarationName);
            return _document.GetAttributeName(declaration);
        }

        if (!SplitName(attributeName, out var prefix, out var localName))
        {
            ReportNamespaceError($"The colon in the name '{attributeName}' does not separate a prefix.");
        }

        if (prefix is null)
        {
            return _document.GetAttributeName(attributeName);
        }

        var address = prefix is DeclarationName
            ? NamespaceAddresses.Xmlns
            : _namespaces.FindAddress(prefix);
        if (string.IsNullOrEmpty(address))
        {
            ReportNamespaceError($"The prefix '{prefix}' of the attribute '{attributeName}' does not have a namespace.");
            return _document.GetAttributeName(attributeName);
        }

        var name = QualifiedName.CreateUnchecked(address, prefix, localName);
        return _document.GetAttributeName(name);
    }

    // The result is false if there is a colon that does not separate two names. The whole name is the local one then.
    private static bool SplitName(string name, out string? prefix, out string localName)
    {
        prefix = null;
        localName = name;
        var colon = name.IndexOf(':');
        if (colon < 0)
        {
            return true;
        }

        var rest = name.AsSpan(colon + 1);
        if (colon == 0 || rest.Contains(':') || !XmlCharacters.IsName(rest))
        {
            return false;
        }

        prefix = name[..colon];
        localName = rest.ToString();
        return true;
    }

    private readonly struct OpenElement
    {
        public string TagName { get; }

        // Where the nodes after the end tag go.
        public ContainerNode Parent { get; }

        public OpenElement(string tagName, ContainerNode parent)
        {
            TagName = tagName;
            Parent = parent;
        }
    }
}
