using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using HyperText.Dom;
using HyperText.Fuzzer;
using HyperText.Parsing;

namespace HyperText.Benchmarks;

// The messages with their trees, and the operations to measure. Each operation leaves the trees as
// they were.
internal sealed class BenchmarkInput
{
    // An operation adds this attribute and removes it again, so it must not occur in a message.
    private const string ChangedAttribute = "data-html-benchmarks";

    private readonly ImmutableArray<Seed> _messages;
    private readonly HtmlParser _parser = new(new HtmlParserOptions());
    private readonly List<string> _markup = [];
    private readonly List<Document> _documents = [];
    private readonly List<Node> _copies = [];
    private readonly List<Element> _elements = [];
    private readonly List<Text> _textNodes = [];

    public int MessageCount => _messages.Length;

    public long CharacterCount { get; }

    public long NodeCount { get; }

    // What the trees keep in memory, together with their text.
    public long TreeSize { get; }

    // Contains a part of every result, so that the compiler cannot leave out the work.
    public long Checksum { get; private set; }

    public BenchmarkInput(ImmutableArray<Seed> messages)
    {
        _messages = messages;
        foreach (var message in messages)
        {
            var text = HtmlDecoder.Decode(message.Bytes, message.Charset).Text;
            _markup.Add(text);
            CharacterCount += text.Length;
        }

        var sizeBefore = GC.GetTotalMemory(true);
        foreach (var text in _markup)
        {
            _documents.Add(_parser.ParseDocument(text, CancellationToken.None).Document);
        }

        TreeSize = GC.GetTotalMemory(true) - sizeBefore;
        foreach (var document in _documents)
        {
            _copies.Add(document.Clone(true));
            foreach (var node in document.Descendants)
            {
                NodeCount++;
                if (node is Element element)
                {
                    _elements.Add(element);
                }
                else if (node is Text text)
                {
                    _textNodes.Add(text);
                }
            }
        }
    }

    public void Decode()
    {
        foreach (var message in _messages)
        {
            Checksum += HtmlDecoder.Decode(message.Bytes, message.Charset).Text.Length;
        }
    }

    public void Parse()
    {
        foreach (var text in _markup)
        {
            Checksum += (int)_parser.ParseDocument(text, CancellationToken.None).Document.Mode;
        }
    }

    public void VisitNodes()
    {
        foreach (var document in _documents)
        {
            foreach (var node in document.Descendants)
            {
                Checksum += (int)node.Kind;
            }
        }
    }

    public void ReadAttributes()
    {
        foreach (var element in _elements)
        {
            Checksum += element.GetAttribute(HtmlAttribute.Style)?.Length ?? 0;
            Checksum += element.GetAttribute(HtmlAttribute.Class)?.Length ?? 0;
            Checksum += element.GetAttribute(HtmlAttribute.Href)?.Length ?? 0;
        }
    }

    public void ReadText()
    {
        foreach (var document in _documents)
        {
            Checksum += document.DocumentElement?.TextContent?.Length ?? 0;
        }
    }

    public void Copy()
    {
        foreach (var document in _documents)
        {
            Checksum += (int)document.Clone(true).Kind;
        }
    }

    public void Compare()
    {
        for (var i = 0; i < _documents.Count; i++)
        {
            Checksum += _documents[i].IsEqualTo(_copies[i])
                ? 1
                : 0;
        }
    }

    public void Serialize()
    {
        foreach (var document in _documents)
        {
            Checksum += HtmlSerializer.Serialize(document).Length;
        }
    }

    public void ChangeAttributes()
    {
        foreach (var element in _elements)
        {
            element.SetAttribute(ChangedAttribute, "");
            element.RemoveAttribute(ChangedAttribute);
        }
    }

    public void MoveTextNodes()
    {
        foreach (var node in _textNodes)
        {
            if (node.Parent is not { } parent)
            {
                continue;
            }

            var next = node.NextSibling;
            node.Remove();
            parent.InsertBefore(node, next);
        }
    }
}
