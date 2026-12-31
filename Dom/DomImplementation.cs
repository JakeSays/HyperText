namespace HyperText.Dom;

/// <summary>
/// Creates other documents and doctypes. The new documents use the same
/// <see cref="MicrotaskQueue" />.
/// </summary>
public sealed class DomImplementation
{
    private readonly Document _document;

    internal DomImplementation(Document document)
    {
        _document = document;
    }

    /// <summary>
    /// Creates a doctype that belongs to this document, but is not in its tree yet.
    /// </summary>
    /// <param name="name">The name, which is "html" for an HTML document.</param>
    /// <param name="publicId">The public identifier, or an empty string.</param>
    /// <param name="systemId">The system identifier, or an empty string.</param>
    /// <returns>The node.</returns>
    /// <exception cref="DomException">
    /// The name contains white space or another character that ends it.
    /// </exception>
    public DocumentType CreateDocumentType(string name, string publicId = "", string systemId = "")
    {
        return _document.CreateDocumentType(name, publicId, systemId);
    }

    /// <summary>Creates an XML document.</summary>
    /// <param name="namespaceUri">
    /// The URI of the namespace of the outermost element, or null. It also decides the content type
    /// of the document.
    /// </param>
    /// <param name="qualifiedName">
    /// The name of the outermost element, or null for an empty document.
    /// </param>
    /// <param name="documentType">The doctype, or null.</param>
    /// <returns>The document.</returns>
    /// <exception cref="DomException">
    /// The name is not valid or does not fit the namespace.
    /// </exception>
    public Document CreateDocument(string? namespaceUri, string? qualifiedName, DocumentType? documentType = null)
    {
        var contentType = namespaceUri switch
        {
            NamespaceUris.Html => Document.XhtmlContentType,
            NamespaceUris.Svg => Document.SvgContentType,
            _ => Document.XmlContentType,
        };
        var document = new Document(DocumentFormat.Xml, contentType, _document.Microtasks);
        var root = string.IsNullOrEmpty(qualifiedName)
            ? null
            : document.CreateElementWithNamespace(namespaceUri, qualifiedName);
        if (documentType is not null)
        {
            document.AppendChild(documentType);
        }

        if (root is not null)
        {
            document.AppendChild(root);
        }

        return document;
    }

    /// <summary>Creates an HTML document with a head and a body.</summary>
    /// <param name="title">
    /// The title. If this is null, the document lacks a <c>title</c> element.
    /// </param>
    /// <returns>The document.</returns>
    public Document CreateHtmlDocument(string? title = null)
    {
        var document = new Document(DocumentFormat.Html, Document.HtmlContentType, _document.Microtasks);
        document.AppendChild(document.CreateDocumentType("html", "", ""));
        var root = document.AppendChild(document.CreateElement(HtmlTag.Html));
        var head = root.AppendChild(document.CreateElement(HtmlTag.Head));
        if (title is not null)
        {
            var titleElement = head.AppendChild(document.CreateElement(HtmlTag.Title));
            titleElement.AppendChild(document.CreateText(title));
        }

        root.AppendChild(document.CreateElement(HtmlTag.Body));
        return document;
    }
}
