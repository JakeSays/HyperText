using System.Collections.Generic;
using System.Text;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;

namespace HyperText.TestApp.Tree;

// A line in the tree of a document. The entries below it are only created when the user opens it.
internal sealed class TreeEntry
{
    private const int MaximumTextLength = 100;

    private List<TreeEntry>? _children;

    public Node Node { get; }

    public string Text { get; }

    // The content of the page or of the SVG file starts below these elements.
    public bool IsInitiallyOpen => Node is Document or HtmlElement { Tag: HtmlTag.Html or HtmlTag.Body } or SvgRootElement { Parent: Document };

    public List<TreeEntry> Children => _children ??= CreateChildren();

    public TreeEntry(Node node)
    {
        Node = node;
        Text = Describe(node);
    }

    private static string Describe(Node node)
    {
        return node switch
        {
            Element element => DescribeElement(element),
            Text text => $"\"{Shorten(text.Data)}\"",
            Comment comment => $"<!-- {Shorten(comment.Data)} -->",
            DocumentType type => $"<!DOCTYPE {type.Name}>",
            Document => "Document",
            _ => node.ToString() ?? "",
        };
    }

    private static string DescribeElement(Element element)
    {
        var text = new StringBuilder("<").Append(element.Name.QualifiedName);
        foreach (var attribute in element.Attributes.Entries)
        {
            text.Append(' ').Append(attribute.Name).Append("=\"").Append(Shorten(attribute.Value)).Append('"');
        }

        return text.Append('>').ToString();
    }

    private static string Shorten(string text)
    {
        var line = text.ReplaceLineEndings(" ").Trim();
        return line.Length > MaximumTextLength
            ? line[..MaximumTextLength] + "…"
            : line;
    }

    private List<TreeEntry> CreateChildren()
    {
        var children = new List<TreeEntry>();
        if (Node is ContainerNode container)
        {
            foreach (var child in container.Children)
            {
                // Spaces between elements only make the tree longer.
                if (child is not Text text || !string.IsNullOrWhiteSpace(text.Data))
                {
                    children.Add(new TreeEntry(child));
                }
            }
        }

        return children;
    }
}
