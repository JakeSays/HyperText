using System.Text;
using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Parsing;

/// <summary>
/// Turns a tree into XML, by the rules of the DOM Parsing and Serialization standard.
/// </summary>
/// <remarks>
/// Elements and attributes get the namespace declarations that they need, and declarations that say
/// something else disappear. In a few cases, the rules of the standard would declare the same
/// prefix twice or use a prefix that means something else at this place. The result here is correct
/// then, as in Chromium.
/// </remarks>
public static class XmlSerializer
{
    /// <summary>Creates the markup of a node with everything in it.</summary>
    /// <param name="node">
    /// The node. For a document or a fragment, this is the markup of its children.
    /// </param>
    /// <param name="requiresValidXml">
    /// Whether an error is better than a result that is not XML. HTML allows tags and comments that
    /// XML cannot express.
    /// </param>
    /// <returns>The markup.</returns>
    /// <exception cref="DomException">
    /// The tree contains something that is not possible in XML.
    /// </exception>
    public static string Serialize(Node node, bool requiresValidXml = false)
    {
        var output = new StringBuilder();
        Serialize(node, output, requiresValidXml);
        return output.ToString();
    }

    /// <summary>Creates the markup of a node with everything in it.</summary>
    /// <param name="node">
    /// The node. For a document or a fragment, this is the markup of its children.
    /// </param>
    /// <param name="output">Receives the markup, after the text that it already contains.</param>
    /// <param name="requiresValidXml">
    /// Whether an error is better than a result that is not XML.
    /// </param>
    /// <exception cref="DomException">
    /// The tree contains something that is not possible in XML.
    /// </exception>
    public static void Serialize(Node node, StringBuilder output, bool requiresValidXml = false)
    {
        Append(output, node, requiresValidXml);
    }

    /// <summary>
    /// Creates the markup of everything inside a node, but not of the node itself.
    /// </summary>
    /// <param name="node">The node. For a template, this is the markup of its contents.</param>
    /// <param name="requiresValidXml">
    /// Whether an error is better than a result that is not XML.
    /// </param>
    /// <returns>The markup. It does not depend on declarations around it.</returns>
    /// <exception cref="DomException">
    /// The tree contains something that is not possible in XML.
    /// </exception>
    public static string SerializeContent(ContainerNode node, bool requiresValidXml = false)
    {
        var output = new StringBuilder();
        AppendContent(output, node, requiresValidXml);
        return output.ToString();
    }

    /// <summary>Adds the markup of a node with everything in it to other text.</summary>
    /// <param name="output">Receives the markup.</param>
    /// <param name="node">
    /// The node. For a document or a fragment, this is the markup of its children.
    /// </param>
    /// <param name="requiresValidXml">
    /// Whether an error is better than a result that is not XML.
    /// </param>
    /// <exception cref="DomException">
    /// The tree contains something that is not possible in XML.
    /// </exception>
    public static void Append(StringBuilder output, Node node, bool requiresValidXml = false)
    {
        if (requiresValidXml && node is Document { DocumentElement: null })
        {
            throw new DomException(DomErrorKind.InvalidState, "An XML document needs a root element.");
        }

        var writer = new XmlTreeWriter(output, requiresValidXml);
        writer.Write(node);
    }

    /// <summary>Adds the markup of everything inside a node to other text.</summary>
    /// <param name="output">Receives the markup.</param>
    /// <param name="node">The node. For a template, this is the markup of its contents.</param>
    /// <param name="requiresValidXml">
    /// Whether an error is better than a result that is not XML.
    /// </param>
    /// <exception cref="DomException">
    /// The tree contains something that is not possible in XML.
    /// </exception>
    public static void AppendContent(StringBuilder output, ContainerNode node, bool requiresValidXml = false)
    {
        var writer = new XmlTreeWriter(output, requiresValidXml);
        var content = node is TemplateElement template
            ? template.Contents
            : node;
        writer.WriteChildren(content);
    }
}
