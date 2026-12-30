using System;
using System.Collections.Generic;
using System.Text;

namespace HyperText.Dom.Tests;

// A small tree with an optional range, created from a short notation: div(p('a{b') !note! b('c}d')) has two elements with
// text and a comment between them. The braces are the ends of the range, inside of text or between children. A fragment
// is #(…).
internal sealed class TreeSample
{
    private readonly string _notation;
    private int _index;
    private DomPosition? _start;
    private DomPosition? _end;

    public Document Document { get; }

    public Node Root { get; }

    public DomRange Range { get; }

    public TreeSample(string notation)
        : this(notation, new Document())
    {
    }

    public TreeSample(string notation, Document document)
    {
        _notation = notation;
        Document = document;
        Root = ReadNode();
        Range = document.CreateRange();
        if (_start is { } start && _end is { } end)
        {
            Range.SetStart(start.Node, start.Offset);
            Range.SetEnd(end.Node, end.Offset);
        }
    }

    // Finds the first element with this tag.
    public Element Find(HtmlTag tag)
    {
        for (var node = Root; node is not null; node = node.GetNext(Root))
        {
            if (node is Element element && element.Tag == tag)
            {
                return element;
            }
        }

        throw new ArgumentException("The tree lacks this element.", nameof(tag));
    }

    public string Describe()
    {
        return Describe(Root, Range);
    }

    public static string Describe(Node node, AbstractDomRange? range = null)
    {
        var output = new StringBuilder();
        Append(output, node, range);
        return output.ToString();
    }

    private static void Append(StringBuilder output, Node node, AbstractDomRange? range)
    {
        switch (node)
        {
            case Text text:
                output.Append('\'').Append(MarkText(text, range)).Append('\'');
                return;
            case Comment comment:
                output.Append('!').Append(MarkText(comment, range)).Append('!');
                return;
            case Element element:
                output.Append(element.Name.QualifiedName);
                foreach (var attribute in element.Attributes.Entries)
                {
                    output.Append('[').Append(attribute.Name.QualifiedName).Append('=').Append(attribute.Value).Append(']');
                }

                break;
            default:
                output.Append('#');
                break;
        }

        var items = new List<string>();
        var index = 0;
        for (var child = node.FirstChild; child is not null; child = child.NextSibling)
        {
            AddMarks(items, node, index, range);
            var item = new StringBuilder();
            Append(item, child, range);
            items.Add(item.ToString());
            index++;
        }

        AddMarks(items, node, index, range);
        if (items.Count > 0)
        {
            output.Append('(').AppendJoin(' ', items).Append(')');
        }
    }

    private static string MarkText(CharacterData node, AbstractDomRange? range)
    {
        var text = node.Data;
        if (range is null)
        {
            return text;
        }

        if (range.End.Node == node)
        {
            text = text.Insert(range.End.Offset, "}");
        }

        return range.Start.Node == node
            ? text.Insert(range.Start.Offset, "{")
            : text;
    }

    private static void AddMarks(List<string> items, Node node, int index, AbstractDomRange? range)
    {
        if (range is not null && range.Start.Node == node && range.Start.Offset == index)
        {
            items.Add("{");
        }

        if (range is not null && range.End.Node == node && range.End.Offset == index)
        {
            items.Add("}");
        }
    }

    private Node ReadNode()
    {
        switch (_notation[_index])
        {
            case '\'':
                return ReadText(Document.CreateText(""));
            case '!':
                return ReadText(Document.CreateComment(""));
            case '#':
                _index++;
                return ReadChildren(Document.CreateFragment());
            default:
                var start = _index;
                while (_index < _notation.Length && char.IsAsciiLetterOrDigit(_notation[_index]))
                {
                    _index++;
                }

                return ReadChildren(Document.CreateElement(_notation[start.._index]));
        }
    }

    private CharacterData ReadText(CharacterData node)
    {
        var mark = _notation[_index];
        _index++;
        var data = new StringBuilder();
        while (_notation[_index] != mark)
        {
            if (!ReadMark(node, data.Length))
            {
                data.Append(_notation[_index]);
                _index++;
            }
        }

        _index++;
        node.Data = data.ToString();
        return node;
    }

    private ContainerNode ReadChildren(ContainerNode parent)
    {
        if (_index == _notation.Length || _notation[_index] is not '(')
        {
            return parent;
        }

        _index++;
        var count = 0;
        while (_notation[_index] is not ')')
        {
            if (_notation[_index] is ' ')
            {
                _index++;
            }
            else if (!ReadMark(parent, count))
            {
                parent.AppendChild(ReadNode());
                count++;
            }
        }

        _index++;
        return parent;
    }

    private bool ReadMark(Node node, int offset)
    {
        switch (_notation[_index])
        {
            case '{':
                _start = new DomPosition(node, offset);
                _index++;
                return true;
            case '}':
                _end = new DomPosition(node, offset);
                _index++;
                return true;
            default:
                return false;
        }
    }
}
