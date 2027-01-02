using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using HyperText.Dom.Elements;

namespace HyperText.Dom;

/// <summary>The root of a tree. Every node of the tree is created by its document.</summary>
public sealed partial class Document : ContainerNode
{
    internal const string HtmlContentType = "text/html";
    internal const string XhtmlContentType = "application/xhtml+xml";
    internal const string SvgContentType = "image/svg+xml";
    internal const string XmlContentType = "application/xml";

    private readonly SharedStrings _strings = new();
    private readonly SharedAttributeSets _attributeSets = new();
    private readonly UnknownNames _unknownNames = new();

    /// <summary>The language of the markup.</summary>
    public DocumentFormat Format { get; }

    /// <summary>
    /// The media type of the markup, such as <c>text/html</c> or <c>image/svg+xml</c>.
    /// </summary>
    public string ContentType { get; }

    /// <summary>
    /// Work that waits until the current operation is complete. Documents that were created by the
    /// <see cref="Implementation" /> of this one share the queue.
    /// </summary>
    public MicrotaskQueue Microtasks { get; }

    /// <summary>Creates other documents and doctypes.</summary>
    public DomImplementation Implementation => field ??= new DomImplementation(this);

    /// <summary>Always <c>#document</c>.</summary>
    public override string NodeName => "#document";

    /// <summary>Always null. Setting the value does nothing.</summary>
    public override string? TextContent
    {
        get => null;
        set
        {
        }
    }

    /// <summary>The mode that the doctype led to.</summary>
    public DocumentMode Mode { get; internal set; }

    /// <summary>The doctype, or null if the document lacks one.</summary>
    public DocumentType? DocumentType
    {
        get
        {
            foreach (var child in Children)
            {
                if (child is DocumentType documentType)
                {
                    return documentType;
                }
            }

            return null;
        }
    }

    /// <summary>The outermost element, which is <c>html</c> in every parsed document.</summary>
    public Element? DocumentElement
    {
        get
        {
            foreach (var child in Children)
            {
                if (child is Element element)
                {
                    return element;
                }
            }

            return null;
        }
    }

    /// <summary>The <c>head</c> element, or null if it is missing.</summary>
    public HeadElement? Head => (HeadElement?)FindChildOfHtml(HtmlTag.Head, HtmlTag.Head);

    /// <summary>
    /// The <c>body</c> element, or the <c>frameset</c> that old documents can have instead. A new
    /// element replaces the current one.
    /// </summary>
    /// <exception cref="DomException">
    /// The new element is another one, or the document is empty.
    /// </exception>
    [DisallowNull]
    public HtmlElement? Body
    {
        get => FindChildOfHtml(HtmlTag.Body, HtmlTag.Frameset);
        set
        {
            if (value?.Tag is not (HtmlTag.Body or HtmlTag.Frameset))
            {
                throw new DomException(DomErrorKind.HierarchyRequest, "Only a 'body' or 'frameset' element can be the body of a document.");
            }

            var current = Body;
            if (current == value)
            {
                return;
            }

            if (current is not null)
            {
                current.ReplaceWith(value);
                return;
            }

            var root = DocumentElement ?? throw new DomException(DomErrorKind.HierarchyRequest, "The document does not have an 'html' element.");
            root.AppendChild(value);
        }
    }

    internal override bool IsTreeScope => true;

    internal bool IsXml => Format is DocumentFormat.Xml;

    /// <summary>Creates an empty document.</summary>
    /// <param name="format">The language of the markup.</param>
    /// <param name="contentType">
    /// The media type of the markup. If this is null, the type is <c>text/html</c> or
    /// <c>application/xml</c>.
    /// </param>
    public Document(DocumentFormat format = DocumentFormat.Html, string? contentType = null)
        : this(format, contentType ?? GetContentType(format), new MicrotaskQueue())
    {
    }

    internal Document(DocumentFormat format, string contentType, MicrotaskQueue microtasks)
        : base(NodeKind.Document, null)
    {
        Format = format;
        ContentType = contentType;
        Microtasks = microtasks;
    }

    /// <summary>Finds the name object for an element in any namespace, or creates one.</summary>
    /// <param name="namespaceUri">The URI of the namespace, or null.</param>
    /// <param name="qualifiedName">The name with its prefix, if it has one.</param>
    /// <returns>The name object.</returns>
    /// <exception cref="DomException">
    /// The name is not valid or does not fit the namespace.
    /// </exception>
    public ElementName GetElementName(string? namespaceUri, string qualifiedName)
    {
        var name = QualifiedName.Parse(namespaceUri, qualifiedName, true);
        return _unknownNames.GetElementName(name);
    }

    /// <summary>Finds the name object for an attribute in any namespace, or creates one.</summary>
    /// <param name="namespaceUri">The URI of the namespace, or null.</param>
    /// <param name="qualifiedName">The name with its prefix, if it has one.</param>
    /// <returns>The name object.</returns>
    /// <exception cref="DomException">
    /// The name is not valid or does not fit the namespace.
    /// </exception>
    public AttributeName GetAttributeName(string? namespaceUri, string qualifiedName)
    {
        var name = QualifiedName.Parse(namespaceUri, qualifiedName, false);
        return _unknownNames.GetAttributeName(name);
    }

    /// <summary>
    /// Finds the name object for an element, or creates one if the name is new to this document.
    /// </summary>
    /// <param name="markupNamespace">HTML, SVG or MathML.</param>
    /// <param name="localName">
    /// The name. The search is case-sensitive, and HTML uses lowercase letters.
    /// </param>
    /// <returns>The name object.</returns>
    public ElementName GetElementName(MarkupNamespace markupNamespace, ReadOnlySpan<char> localName)
    {
        var known = ElementName.FindKnown(markupNamespace, localName);
        return known ?? _unknownNames.GetElementName(markupNamespace, localName);
    }

    // For the XML parser. Most elements belong to a known namespace and lack a prefix.
    internal ElementName GetElementName(QualifiedName name)
    {
        var markupNamespace = name.Prefix is null
            ? NamespaceUris.FindNamespace(name.NamespaceUri)
            : MarkupNamespace.Other;
        return markupNamespace is MarkupNamespace.Html or MarkupNamespace.Svg or MarkupNamespace.MathMl
            ? GetElementName(markupNamespace, name.LocalName)
            : _unknownNames.GetElementName(name);
    }

    internal AttributeName GetAttributeName(QualifiedName name)
    {
        return name.NamespaceUri is null
            ? GetAttributeName(name.LocalName)
            : _unknownNames.GetAttributeName(name);
    }

    // For a tag inside an element that code created in any namespace. The new element belongs to
    // the same one.
    internal ElementName GetElementNameInNamespace(ElementName other, string localName)
    {
        if (other.Namespace is MarkupNamespace.Html or MarkupNamespace.Svg or MarkupNamespace.MathMl)
        {
            return GetElementName(other.Namespace, localName);
        }

        var name = QualifiedName.CreateUnchecked(other.NamespaceUri, localName);
        return _unknownNames.GetElementName(name);
    }

    /// <summary>
    /// Finds the name object for an attribute, or creates one if the name is new to this document.
    /// </summary>
    /// <param name="localName">
    /// The name. The search is case-sensitive, and HTML uses lowercase letters.
    /// </param>
    /// <returns>The name object.</returns>
    public AttributeName GetAttributeName(ReadOnlySpan<char> localName)
    {
        var known = HtmlAttributeNames.Find(localName);
        return known ?? _unknownNames.GetAttributeName(localName);
    }

    /// <summary>Creates an HTML element that is not in the tree yet.</summary>
    /// <param name="tag">Any value except <see cref="HtmlTag.Unknown" />.</param>
    /// <returns>An element that lacks attributes and children.</returns>
    public Element CreateElement(HtmlTag tag)
    {
        var name = HtmlElementNames.GetElementName(tag);
        return CreateElement(name);
    }

    /// <summary>Creates an HTML element with attributes that is not in the tree yet.</summary>
    /// <param name="tag">Any value except <see cref="HtmlTag.Unknown" />.</param>
    /// <param name="attributes">
    /// The attributes. If a name occurs several times, only the first attribute counts, as in
    /// markup.
    /// </param>
    /// <returns>An element that lacks children.</returns>
    public Element CreateElement(HtmlTag tag, params ReadOnlySpan<ElementAttribute> attributes)
    {
        return CreateElement(HtmlElementNames.GetElementName(tag), attributes);
    }

    /// <summary>Creates an element that is not in the tree yet.</summary>
    /// <param name="localName">The name of the tag. An HTML document ignores its case.</param>
    /// <returns>
    /// An HTML element that lacks attributes and children. In an XML document that is not XHTML,
    /// the element does not have a namespace.
    /// </returns>
    /// <exception cref="DomException">The name is not valid.</exception>
    public Element CreateElement(string localName)
    {
        return CreateElement(GetElementNameForCode(localName));
    }

    /// <summary>Creates an element in any namespace that is not in the tree yet.</summary>
    /// <param name="namespaceUri">The URI of the namespace, or null.</param>
    /// <param name="qualifiedName">The name with its prefix, if it has one.</param>
    /// <returns>An element that lacks attributes and children.</returns>
    /// <exception cref="DomException">
    /// The name is not valid or does not fit the namespace.
    /// </exception>
    public Element CreateElementWithNamespace(string? namespaceUri, string qualifiedName)
    {
        return CreateElement(GetElementName(namespaceUri, qualifiedName));
    }

    /// <summary>Creates an attribute that does not belong to an element yet.</summary>
    /// <param name="localName">The name. An HTML document ignores its case.</param>
    /// <returns>An attribute with an empty value.</returns>
    /// <exception cref="DomException">The name is not valid.</exception>
    public AttributeNode CreateAttribute(string localName)
    {
        if (!NameRules.IsAttributeLocalName(localName))
        {
            throw new DomException(DomErrorKind.InvalidCharacter, $"The name '{localName}' is not valid.");
        }

        var name = IsXml
            ? localName
            : AsciiLetters.ToLower(localName);
        return new AttributeNode(this, GetAttributeName(name), "");
    }

    /// <summary>
    /// Creates an attribute in any namespace that does not belong to an element yet.
    /// </summary>
    /// <param name="namespaceUri">The URI of the namespace, or null.</param>
    /// <param name="qualifiedName">The name with its prefix, if it has one.</param>
    /// <returns>An attribute with an empty value.</returns>
    /// <exception cref="DomException">
    /// The name is not valid or does not fit the namespace.
    /// </exception>
    public AttributeNode CreateAttributeWithNamespace(string? namespaceUri, string qualifiedName)
    {
        return new AttributeNode(this, GetAttributeName(namespaceUri, qualifiedName), "");
    }

    /// <summary>Creates a marked section of an XML document that is not in the tree yet.</summary>
    /// <param name="data">The text between <c>&lt;![CDATA[</c> and <c>]]&gt;</c>.</param>
    /// <returns>The node.</returns>
    /// <exception cref="DomException">
    /// This is an HTML document, or the text contains the end mark.
    /// </exception>
    public CDataSection CreateCDataSection(string data)
    {
        if (!IsXml)
        {
            throw new DomException(DomErrorKind.NotSupported, "HTML does not have CDATA sections.");
        }

        return data.Contains("]]>", StringComparison.Ordinal)
            ? throw new DomException(DomErrorKind.InvalidCharacter, "A CDATA section must not contain its end mark.")
            : new CDataSection(this, data);
    }

    /// <summary>Creates an element that is not in the tree yet.</summary>
    /// <param name="name">
    /// The name, as <see cref="GetElementName(MarkupNamespace, ReadOnlySpan{char})" /> returns it.
    /// </param>
    /// <returns>An element that lacks attributes and children.</returns>
    public Element CreateElement(ElementName name)
    {
        return CreateCustomizedElement(name, AttributeSet.Empty);
    }

    /// <summary>
    /// Creates an element with attributes that is not in the tree yet. This is faster than to add
    /// the attributes one by one, and elements with equal attributes share the memory for them.
    /// </summary>
    /// <param name="name">
    /// The name, as <see cref="GetElementName(MarkupNamespace, ReadOnlySpan{char})" /> returns it.
    /// </param>
    /// <param name="attributes">
    /// The attributes. If a name occurs several times, only the first attribute counts, as in
    /// markup.
    /// </param>
    /// <returns>An element that lacks children.</returns>
    public Element CreateElement(ElementName name, params ReadOnlySpan<ElementAttribute> attributes)
    {
        return HasRepeatedNames(attributes)
            ? CreateCustomizedElement(name, GetSharedAttributes(RemoveRepeatedNames(attributes)))
            : CreateCustomizedElement(name, GetSharedAttributes(attributes));
    }

    /// <summary>Creates a text node that is not in the tree yet.</summary>
    /// <param name="data">The text itself, not markup.</param>
    /// <returns>The node.</returns>
    public Text CreateText(string data)
    {
        return new Text(this, data);
    }

    /// <summary>Creates a comment that is not in the tree yet.</summary>
    /// <param name="data">The text between <c>&lt;!--</c> and <c>--&gt;</c>.</param>
    /// <returns>The node.</returns>
    public Comment CreateComment(string data)
    {
        return new Comment(this, data);
    }

    /// <summary>Creates a processing instruction that is not in the tree yet.</summary>
    /// <param name="target">The word directly after the question mark.</param>
    /// <param name="data">The text after the target.</param>
    /// <returns>The node.</returns>
    /// <exception cref="DomException">
    /// The target is not an XML name, or the text contains the end mark.
    /// </exception>
    public ProcessingInstruction CreateProcessingInstruction(string target, string data)
    {
        if (!XmlCharacters.IsName(target))
        {
            throw new DomException(DomErrorKind.InvalidCharacter, $"The name '{target}' is not valid.");
        }

        return data.Contains("?>", StringComparison.Ordinal)
            ? throw new DomException(DomErrorKind.InvalidCharacter, "A processing instruction must not contain its end mark.")
            : new ProcessingInstruction(this, target, data);
    }

    /// <summary>
    /// Creates a doctype that is not in the tree yet. The mode of the document stays as it is.
    /// </summary>
    /// <param name="name">The name, which is "html" for an HTML document.</param>
    /// <param name="publicId">The public identifier, or an empty string.</param>
    /// <param name="systemId">The system identifier, or an empty string.</param>
    /// <returns>The node.</returns>
    /// <exception cref="DomException">
    /// The name contains white space or another character that ends it.
    /// </exception>
    public DocumentType CreateDocumentType(string name, string publicId, string systemId)
    {
        return NameRules.IsDoctypeName(name)
            ? new DocumentType(this, name, publicId, systemId)
            : throw new DomException(DomErrorKind.InvalidCharacter, $"The name '{name}' is not valid.");
    }

    /// <summary>Creates an empty fragment.</summary>
    /// <returns>The node.</returns>
    public DocumentFragment CreateFragment()
    {
        return new DocumentFragment(this, null);
    }

    /// <summary>
    /// Finds the first element with an id. The contents of templates are not searched.
    /// </summary>
    /// <param name="id">The id. The search is case-sensitive.</param>
    /// <returns>The element, or null if the id does not occur.</returns>
    public Element? FindElementById(string id)
    {
        return FindById(id);
    }

    internal Element CreateElement(ElementName name, AttributeSet attributes)
    {
        if (name.Tag is not HtmlTag.Unknown)
        {
            return ElementFactory.Create(this, name, attributes);
        }

        switch (name.Namespace)
        {
            case MarkupNamespace.Html:
                return CustomElementName.IsValid(name.LocalName)
                    ? new HtmlElement(this, name, attributes)
                    : new UnknownElement(this, name, attributes);
            case MarkupNamespace.Svg:
                return ElementFactory.CreateSvg(this, name, attributes);
            case MarkupNamespace.MathMl:
                return ElementFactory.CreateMathMl(this, name, attributes);
            case MarkupNamespace.None:
            case MarkupNamespace.XLink:
            case MarkupNamespace.Xml:
            case MarkupNamespace.Xmlns:
            case MarkupNamespace.Other:
                return new Element(this, name, attributes);
            default:
                throw new ArgumentOutOfRangeException(nameof(name), name.Namespace, "The namespace is not defined.");
        }
    }

    internal AttributeSet GetSharedAttributes(ReadOnlySpan<ElementAttribute> entries)
    {
        return _attributeSets.GetSharedSet(entries);
    }

    internal string GetSharedString(ReadOnlySpan<char> text)
    {
        return _strings.GetSharedString(text);
    }

    // Nearly all elements have a few attributes, for which a set would be slower.
    private static bool HasRepeatedNames(ReadOnlySpan<ElementAttribute> attributes)
    {
        const int MaximumSimpleCount = 16;
        if (attributes.Length > MaximumSimpleCount)
        {
            return RemoveRepeatedNames(attributes).Length < attributes.Length;
        }

        for (var i = 1; i < attributes.Length; i++)
        {
            for (var k = 0; k < i; k++)
            {
                if (attributes[i].Name.Equals(attributes[k].Name))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static ElementAttribute[] RemoveRepeatedNames(ReadOnlySpan<ElementAttribute> attributes)
    {
        var names = new HashSet<AttributeName>();
        var result = new List<ElementAttribute>(attributes.Length);
        foreach (var attribute in attributes)
        {
            if (names.Add(attribute.Name))
            {
                result.Add(attribute);
            }
        }

        return [.. result];
    }

    private Element CreateCustomizedElement(ElementName name, AttributeSet attributes)
    {
        var element = CreateElement(name, attributes);
        return UsesRegistries
            ? element.CustomizeAtOnce()
            : element;
    }

    private protected override Node CloneAlone(Document document)
    {
        return new Document(Format, ContentType, Microtasks)
        {
            Mode = Mode,
            Encoding = Encoding,
            Uri = Uri,
        };
    }

    // HTML ignores the case of the name. In an XML document that is not XHTML, the element does not
    // have a namespace.
    private ElementName GetElementNameForCode(string localName)
    {
        if (!NameRules.IsElementLocalName(localName))
        {
            throw new DomException(DomErrorKind.InvalidCharacter, $"The name '{localName}' is not valid.");
        }

        if (IsXml && ContentType is not XhtmlContentType)
        {
            return _unknownNames.GetElementName(QualifiedName.CreateUnchecked(null, localName));
        }

        var name = IsXml
            ? localName
            : AsciiLetters.ToLower(localName);
        return GetElementName(MarkupNamespace.Html, name);
    }

    private static string GetContentType(DocumentFormat format)
    {
        return format switch
        {
            DocumentFormat.Html => HtmlContentType,
            DocumentFormat.Xml => XmlContentType,
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "The format is not defined."),
        };
    }

    private HtmlElement? FindChildOfHtml(HtmlTag tag, HtmlTag alternativeTag)
    {
        if (DocumentElement is not { Tag: HtmlTag.Html } root)
        {
            return null;
        }

        foreach (var child in root.Children)
        {
            if (child is HtmlElement element && (element.Tag == tag || element.Tag == alternativeTag))
            {
                return element;
            }
        }

        return null;
    }
}
