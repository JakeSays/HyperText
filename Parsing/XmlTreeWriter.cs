using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Parsing;

// Creates the markup for XmlSerializer.
internal sealed class XmlTreeWriter
{
    private const string DeclarationName = "xmlns";
    private const string XmlPrefix = "xml";
    private const string GeneratedPrefix = "ns";

    private readonly StringBuilder _output;
    private readonly bool _requiresValidXml;
    private readonly XmlNamespaces _namespaces = new();

    // Each frame contains the nodes that are left at one level of the tree, so a deep tree does not need recursion.
    private readonly Stack<SiblingList> _frames = new();

    // The prefixes that an element declares itself.
    private readonly HashSet<string> _localPrefixes = new(StringComparer.Ordinal);

    // For the next prefix that does not exist in the tree.
    private int _prefixNumber = 1;

    public XmlTreeWriter(StringBuilder output, bool requiresValidXml)
    {
        _output = output;
        _requiresValidXml = requiresValidXml;
    }

    public void Write(Node node)
    {
        WriteNode(node, null);
        WriteFrames();
    }

    public void WriteChildren(ContainerNode node)
    {
        _frames.Push(new SiblingList(node.FirstChild, null, null));
        WriteFrames();
    }

    private void WriteFrames()
    {
        while (_frames.TryPop(out var frame))
        {
            if (frame.Next is { } node)
            {
                _frames.Push(new SiblingList(node.NextSibling, frame.EndTagName, frame.DefaultNamespace));
                WriteNode(node, frame.DefaultNamespace);
            }
            else if (frame.EndTagName is not null)
            {
                _output.Append("</").Append(frame.EndTagName).Append('>');
                _namespaces.EndElement();
            }
        }
    }

    // The default namespace comes from the markup around the node, or is null.
    private void WriteNode(Node node, string? defaultNamespace)
    {
        switch (node)
        {
            case Element element:
                WriteElement(element, defaultNamespace);
                break;
            case CDataSection section:
                _output.Append("<![CDATA[").Append(section.Data).Append("]]>");
                break;
            case Text text:
                RequireCharacters(text.Data);
                MarkupEscaper.AppendXmlText(_output, text.Data);
                break;
            case Comment comment:
                RequireCharacters(comment.Data);
                Require(!comment.Data.Contains("--") && !comment.Data.EndsWith('-'), "A comment in XML cannot contain '--' or end with '-'.");
                _output.Append("<!--").Append(comment.Data).Append("-->");
                break;
            case ProcessingInstruction instruction:
                WriteInstruction(instruction);
                break;
            case DocumentType doctype:
                WriteDoctype(doctype);
                break;
            case ContainerNode container:
                _frames.Push(new SiblingList(container.FirstChild, null, defaultNamespace));
                break;
            case AttributeNode:
                // An attribute alone is not markup.
                break;
            default:
                throw new UnreachableException();
        }
    }

    private void WriteInstruction(ProcessingInstruction instruction)
    {
        var isPossible = !instruction.Target.Contains(':') && !instruction.Target.Equals(XmlPrefix, StringComparison.OrdinalIgnoreCase);
        Require(isPossible, $"The target '{instruction.Target}' is not possible in XML.");
        RequireCharacters(instruction.Data);
        Require(!instruction.Data.Contains("?>"), "A processing instruction cannot contain '?>'.");
        _output.Append("<?").Append(instruction.Target).Append(' ').Append(instruction.Data).Append("?>");
    }

    private void WriteDoctype(DocumentType doctype)
    {
        var hasValidIdentifiers = !doctype.PublicId.AsSpan().ContainsAnyExcept(XmlMarkupReader.PublicIdentifierCharacters)
            && !(doctype.SystemId.Contains('"') && doctype.SystemId.Contains('\''));
        Require(hasValidIdentifiers, "An identifier of the doctype is not possible in XML.");
        RequireCharacters(doctype.SystemId);
        _output.Append("<!DOCTYPE ").Append(doctype.Name);
        if (doctype.PublicId is not "")
        {
            _output.Append(" PUBLIC \"").Append(doctype.PublicId).Append('"');
        }
        else if (doctype.SystemId is not "")
        {
            _output.Append(" SYSTEM");
        }

        if (doctype.SystemId is not "")
        {
            _output.Append(" \"").Append(doctype.SystemId).Append('"');
        }

        _output.Append('>');
    }

    private void WriteElement(Element element, string? defaultNamespace)
    {
        var name = element.Name;
        RequireName(name.LocalName);
        _namespaces.BeginElement();
        var ownDefault = BindAttributes(element);
        _output.Append('<');

        // This changes the default namespace for the children.
        var childNamespace = defaultNamespace;
        var tagName = WriteTagName(element, ownDefault, ref childNamespace, out var dropsOwnDefault);
        WriteAttributes(element, dropsOwnDefault);

        ContainerNode content = element is TemplateElement template
            ? template.Contents
            : element;
        if (content.FirstChild is null && name.Namespace is not MarkupNamespace.Html)
        {
            _output.Append("/>");
            _namespaces.EndElement();
            return;
        }

        if (content.FirstChild is null && IsVoid(name.LocalName))
        {
            _output.Append(" />");
            _namespaces.EndElement();
            return;
        }

        _output.Append('>');
        _frames.Push(new SiblingList(content.FirstChild, tagName, childNamespace));
    }

    // The result is the default namespace that the element declares, or null. In an HTML document, such an attribute does not
    // have a namespace itself.
    private string? BindAttributes(Element element)
    {
        string? ownDefault = null;
        _localPrefixes.Clear();
        foreach (var attribute in element.Attributes.Entries)
        {
            if (IsDefaultDeclaration(attribute.Name))
            {
                ownDefault = attribute.Value;
            }
            else if (attribute.Name is { Namespace: MarkupNamespace.Xmlns, Prefix: not null } name)
            {
                _localPrefixes.Add(name.LocalName);
                _namespaces.Bind(name.LocalName, attribute.Value);
            }
        }

        return ownDefault;
    }

    // Also adds the declaration that the tag needs. The declaration of the element itself is left out if it is superfluous or
    // wrong.
    private string WriteTagName(Element element, string? ownDefault, ref string? defaultNamespace, out bool dropsOwnDefault)
    {
        var name = element.Name;
        var address = name.NamespaceAddress;
        dropsOwnDefault = false;
        if (defaultNamespace == address)
        {
            dropsOwnDefault = ownDefault is not null;
            var inheritedName = name.Namespace is MarkupNamespace.Xml
                ? $"{XmlPrefix}:{name.LocalName}"
                : name.LocalName;
            _output.Append(inheritedName);
            return inheritedName;
        }

        Require(name.Prefix is not DeclarationName, "An element cannot use the prefix 'xmlns'.");
        var knownPrefix = address is null
            ? null
            : _namespaces.FindPrefix(address, name.Prefix);
        if (knownPrefix is not null)
        {
            if (ownDefault is not null and not NamespaceAddresses.Xml)
            {
                defaultNamespace = GetNamespace(ownDefault);
            }

            var knownName = $"{knownPrefix}:{name.LocalName}";
            _output.Append(knownName);
            return knownName;
        }

        if (name.Prefix is not null && address is not null)
        {
            var prefix = _localPrefixes.Contains(name.Prefix)
                ? CreatePrefix()
                : name.Prefix;
            _namespaces.Bind(prefix, address);
            if (ownDefault is not null)
            {
                defaultNamespace = GetNamespace(ownDefault);
            }

            var prefixedName = $"{prefix}:{name.LocalName}";
            _output.Append(prefixedName);
            WriteDeclaration(prefix, address);
            return prefixedName;
        }

        defaultNamespace = address;
        _output.Append(name.LocalName);
        if (ownDefault is null || GetNamespace(ownDefault) != address)
        {
            dropsOwnDefault = true;
            WriteDeclaration(null, address ?? "");
        }

        return name.LocalName;
    }

    private void WriteAttributes(Element element, bool dropsOwnDefault)
    {
        HashSet<AttributeName>? knownNames = _requiresValidXml
            ? []
            : null;
        foreach (var attribute in element.Attributes.Entries)
        {
            var name = attribute.Name;
            Require(knownNames is null || knownNames.Add(name), $"The attribute '{name}' occurs twice.");
            if (dropsOwnDefault && IsDefaultDeclaration(name))
            {
                continue;
            }

            var prefix = FindAttributePrefix(attribute);
            Require(name.NamespaceAddress is not null || name.LocalName is not DeclarationName, "An attribute cannot have the name 'xmlns'.");
            RequireName(name.LocalName);
            _output.Append(' ');
            if (prefix is not null)
            {
                _output.Append(prefix).Append(':');
            }

            _output.Append(name.LocalName).Append("=\"");
            RequireCharacters(attribute.Value);
            MarkupEscaper.AppendXmlAttribute(_output, attribute.Value);
            _output.Append('"');
        }
    }

    // Declares a prefix if the namespace of the attribute does not have one yet.
    private string? FindAttributePrefix(ElementAttribute attribute)
    {
        var name = attribute.Name;
        if (name.NamespaceAddress is not { } address)
        {
            return null;
        }

        if (name.Namespace is MarkupNamespace.Xmlns)
        {
            var isPossible = attribute.Value is not NamespaceAddresses.Xmlns && (attribute.Value is not "" || name.Prefix is null);
            Require(isPossible, $"The declaration '{name}' is not possible in XML.");
            return name.LocalName is DeclarationName && name.Prefix is null
                ? null
                : DeclarationName;
        }

        if (_namespaces.FindPrefix(address, name.Prefix) is { } knownPrefix)
        {
            return knownPrefix;
        }

        // The prefix of the attribute is as good as any other, unless it stands for something else.
        var prefix = name.Prefix is null or DeclarationName || _namespaces.FindAddress(name.Prefix) is not null
            ? CreatePrefix()
            : name.Prefix;
        _namespaces.Bind(prefix, address);
        WriteDeclaration(prefix, address);
        return prefix;
    }

    private string CreatePrefix()
    {
        while (true)
        {
            var prefix = $"{GeneratedPrefix}{_prefixNumber}";
            _prefixNumber++;
            if (_namespaces.FindAddress(prefix) is null)
            {
                return prefix;
            }
        }
    }

    // If the prefix is null, this declares the default namespace.
    private void WriteDeclaration(string? prefix, string address)
    {
        _output.Append(' ').Append(DeclarationName);
        if (prefix is not null)
        {
            _output.Append(':').Append(prefix);
        }

        _output.Append("=\"");
        RequireCharacters(address);
        MarkupEscaper.AppendXmlAttribute(_output, address);
        _output.Append('"');
    }

    private void RequireName(string name)
    {
        Require(!name.Contains(':') && XmlCharacters.IsName(name), $"The name '{name}' is not possible in XML.");
    }

    private void RequireCharacters(string text)
    {
        Require(!_requiresValidXml || XmlCharacters.FindInvalidCharacter(text) < 0, "The text contains a character that is not possible in XML.");
    }

    private void Require(bool isPossible, string message)
    {
        if (_requiresValidXml && !isPossible)
        {
            throw new DomException(DomErrorKind.InvalidState, message);
        }
    }

    private static bool IsDefaultDeclaration(AttributeName name)
    {
        return name.Prefix is null && name.LocalName is DeclarationName;
    }

    private static string? GetNamespace(string address)
    {
        return address is ""
            ? null
            : address;
    }

    // The standard has its own list here, which differs from the one for HTML.
    private static bool IsVoid(string localName)
    {
        return localName is "area" or "base" or "basefont" or "bgsound" or "br" or "col" or "embed" or "frame" or "hr" or "img" or "input" or "keygen"
            or "link" or "menuitem" or "meta" or "param" or "source" or "track" or "wbr";
    }

    // The nodes from the next one to the last sibling, and the end tag after them.
    private readonly struct SiblingList
    {
        public Node? Next { get; }

        public string? EndTagName { get; }

        public string? DefaultNamespace { get; }

        public SiblingList(Node? next, string? endTagName, string? defaultNamespace)
        {
            Next = next;
            EndTagName = endTagName;
            DefaultNamespace = defaultNamespace;
        }
    }
}
