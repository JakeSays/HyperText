using System.Text;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Elements;

namespace HyperText.Parsing;

/// <summary>Turns XML, for example XHTML or an SVG image, into a tree.</summary>
/// <remarks>
/// <para>
/// Unlike HTML, XML has errors. The first one ends the document, as in all browsers. Only an error
/// in a namespace does not stop the parser.
/// </para>
/// <para>
/// The parser never loads other files. Entities from such files are left out, except for those of
/// the XHTML doctypes, which every browser knows.
/// </para>
/// <para>
/// An instance can be used by several threads at the same time, except for fragments of the same
/// document.
/// </para>
/// </remarks>
public sealed class XmlParser
{
    private const char ByteOrderMark = '\uFEFF';

    private readonly XmlParserOptions _options;

    /// <summary>Creates a parser.</summary>
    /// <param name="options">The limits and rules.</param>
    public XmlParser(XmlParserOptions options)
    {
        _options = options;
    }

    /// <summary>Parses a whole document.</summary>
    /// <param name="markup">
    /// The markup. Its XML declaration can contain any encoding, which does not matter here.
    /// </param>
    /// <param name="contentType">
    /// The media type, such as <c>application/xml</c> or <c>image/svg+xml</c>.
    /// </param>
    /// <param name="cancellationToken">
    /// Stops the operation early. The result then has the nodes that were created so far.
    /// </param>
    /// <returns>The document, the outcome and the error.</returns>
    public XmlDocumentParseResult ParseDocument(string markup, string contentType, CancellationToken cancellationToken)
    {
        // Half of a surrogate pair is an error in XML, but browsers replace it before they parse a
        // document.
        var text = XmlCharacters.FindInvalidCharacter(markup) < 0
            ? markup
            : ReplaceSurrogates(markup);
        var content = text is [ByteOrderMark, ..]
            ? text[1..]
            : text;
        var document = new Document(DocumentFormat.Xml, contentType);
        var builder = new XmlTreeBuilder(document);
        var reader = new XmlMarkupReader(content, _options, builder);
        var outcome = reader.Read(cancellationToken);
        if (_options.ShowsErrors && reader.Error is { } error)
        {
            XmlErrorBox.Insert(document, error);
        }

        return new XmlDocumentParseResult(document, outcome, reader.Error);
    }

    /// <summary>Parses markup that will be the content of an element.</summary>
    /// <param name="markup">The markup, which can start with text.</param>
    /// <param name="contextElement">
    /// The element whose namespaces and prefixes also count for the markup. The element itself does
    /// not change.
    /// </param>
    /// <param name="cancellationToken">
    /// Stops the operation early. The result then has the nodes that were created so far.
    /// </param>
    /// <returns>The nodes, the outcome and the error.</returns>
    public XmlFragmentParseResult ParseFragment(string markup, Element contextElement, CancellationToken cancellationToken)
    {
        return ParseContent(markup, contextElement, contextElement, cancellationToken);
    }

    // The container receives the nodes, and determines the definitions of custom elements.
    internal XmlFragmentParseResult ParseContent(string markup, Element contextElement, ContainerNode? container, CancellationToken cancellationToken)
    {
        using var operation = ChangeOperation.Begin();
        var fragment = contextElement.Document.CreateFragment();
        fragment.BelongsToTemplate = container is TemplateElement or { BelongsToTemplate: true };
        var builder = new XmlTreeBuilder(fragment, contextElement, container?.ChildRegistry ?? default);
        var reader = new XmlMarkupReader(markup, _options, builder);
        var outcome = reader.Read(cancellationToken);
        fragment.Document.UpgradeSubtree(fragment);
        return new XmlFragmentParseResult(fragment, outcome, reader.Error);
    }

    private static string ReplaceSurrogates(string markup)
    {
        var output = new StringBuilder(markup.Length);
        foreach (var character in markup.EnumerateRunes())
        {
            output.Append(character);
        }

        return output.ToString();
    }
}
