using System;
using System.Linq;
using System.Text;
using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Parsing.Tests;

// Describes a tree in the format of the html5lib tests, with one line for each node and attribute.
internal sealed class TreeLog
{
    private readonly StringBuilder _text = new();

    public static string Describe(ContainerNode root)
    {
        var log = new TreeLog();
        log.AddChildren(root, 0);
        return log._text.ToString().TrimEnd('\n');
    }

    private void AddChildren(ContainerNode parent, int depth)
    {
        foreach (var child in parent.Children)
        {
            AddNode(child, depth);
        }
    }

    private void AddNode(Node node, int depth)
    {
        switch (node)
        {
            case DocumentType doctype:
                AddLine(depth, DescribeDoctype(doctype));
                break;
            case Comment comment:
                AddLine(depth, $"<!-- {comment.Data} -->");
                break;
            case ProcessingInstruction instruction:
                AddLine(depth, $"<?{instruction.Target} {instruction.Data}?>");
                break;
            case CDataSection section:
                AddLine(depth, $"<![CDATA[{section.Data}]]>");
                break;
            case Text text:
                AddLine(depth, $"\"{text.Data}\"");
                break;
            case Element element:
                AddElement(element, depth);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(node), node, "The parser does not put this kind of node into a tree.");
        }
    }

    private void AddElement(Element element, int depth)
    {
        AddLine(depth, $"<{GetPrefix(element.Name.Namespace, element.Name.NamespaceAddress)}{element.Name.LocalName}>");
        var attributes = element.Attributes.Entries
            .Select(entry => $"{GetPrefix(entry.Name.Namespace, entry.Name.NamespaceAddress)}{entry.Name.LocalName}=\"{entry.Value}\"")
            .Order(StringComparer.Ordinal);
        foreach (var attribute in attributes)
        {
            AddLine(depth + 1, attribute);
        }

        if (element.ShadowRoot is { } shadowRoot)
        {
            AddLine(depth + 1, "shadow root");
            AddChildren(shadowRoot, depth + 2);
        }

        if (element is TemplateElement template)
        {
            AddLine(depth + 1, "content");
            AddChildren(template.Contents, depth + 2);
        }

        AddChildren(element, depth + 1);
    }

    private void AddLine(int depth, string line)
    {
        _text.Append("| ").Append(' ', 2 * depth).Append(line).Append('\n');
    }

    private static string DescribeDoctype(DocumentType doctype)
    {
        var hasIdentifiers = doctype.PublicId is not "" || doctype.SystemId is not "";
        return hasIdentifiers
            ? $"<!DOCTYPE {doctype.Name} \"{doctype.PublicId}\" \"{doctype.SystemId}\">"
            : $"<!DOCTYPE {doctype.Name}>";
    }

    private static string GetPrefix(MarkupNamespace markupNamespace, string? address)
    {
        switch (markupNamespace)
        {
            case MarkupNamespace.None:
            case MarkupNamespace.Html:
                return "";
            case MarkupNamespace.Svg:
                return "svg ";
            case MarkupNamespace.MathMl:
                return "math ";
            case MarkupNamespace.XLink:
                return "xlink ";
            case MarkupNamespace.Xml:
                return "xml ";
            case MarkupNamespace.Xmlns:
                return "xmlns ";
            case MarkupNamespace.Other:
                return $"{{{address}}} ";
            default:
                throw new ArgumentOutOfRangeException(nameof(markupNamespace), markupNamespace, "The namespace is unknown.");
        }
    }
}
