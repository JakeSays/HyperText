using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;

namespace HyperText.Editing.Spelling;

// Finds the misspelled words in the part of a message that the user has written. The object
// remembers the results of the last paragraphs, so a key press only leads to work for a single one
// of them.
internal sealed class MisspellingFinder
{
    private readonly EditSession _session;
    private readonly SpellChecker _checker;

    // The results of the last call. The key is the first text or symbol of each paragraph.
    private Dictionary<Node, CheckedParagraph> _paragraphs = [];
    private int _version;

    public MisspellingFinder(EditSession session, SpellChecker checker)
    {
        _session = session;
        _checker = checker;
    }

    // The words in the paragraphs of some texts. The caller usually only needs those that the user
    // can see. The positions in the result are only valid until the next change of the message.
    public List<Misspelling> Find(List<Text> texts)
    {
        var previous = _version == _checker.Version
            ? _paragraphs
            : [];
        _version = _checker.Version;
        _paragraphs = [];
        var misspellings = new List<Misspelling>();
        var knownLeaves = new HashSet<Node>();
        foreach (var text in texts)
        {
            if (string.IsNullOrWhiteSpace(text.Data) || knownLeaves.Contains(text) || IsInExcludedPart(text))
            {
                continue;
            }

            var paragraph = _session.Paragraphs.Find(new DomPosition(text, 0));
            if (!paragraph.Leaves.Contains(text))
            {
                continue;
            }

            knownLeaves.UnionWith(paragraph.Leaves);
            var key = paragraph.Leaves[0];
            if (!previous.TryGetValue(key, out var result) || !result.IsValid(paragraph))
            {
                result = new CheckedParagraph(paragraph, FindIn(paragraph));
            }

            _paragraphs[key] = result;
            misspellings.AddRange(result.Misspellings);
        }

        return misspellings;
    }

    // Whether nobody checks an element around a text, or whether it is hidden.
    private bool IsInExcludedPart(Text text)
    {
        for (var element = text.ParentElement; element is not null && element != _session.Root; element = element.ParentElement)
        {
            if (IsExcluded(element) || _session.Tree.Classify(element) is ContentKind.Hidden)
            {
                return true;
            }
        }

        return !_session.Root.Contains(text);
    }

    // Whether the user did not write a part of the document, or whether it does not consist of
    // normal words.
    private bool IsExcluded(Element element)
    {
        const string Off = "false";
        return element.Tag is HtmlTag.Pre or HtmlTag.Code or HtmlTag.Kbd or HtmlTag.Samp or HtmlTag.Tt
            || DocumentParts.IsPart(element)
            || (!_session.Options.CheckQuotes && DocumentParts.IsQuote(element))
            || string.Equals(element.GetAttribute(HtmlAttribute.Spellcheck), Off, StringComparison.OrdinalIgnoreCase);
    }

    private List<Misspelling> FindIn(Paragraph paragraph)
    {
        var misspellings = new List<Misspelling>();
        var text = new VisibleText(_session.Tree, paragraph);
        foreach (var range in _checker.FindErrors(text.Characters))
        {
            if (!IsExcluded(text.GetNode(range.Start), paragraph.Block))
            {
                misspellings.Add(new Misspelling(text.Characters[range.Start..range.End], text.FindStart(range.Start), text.FindPosition(range.End)));
            }
        }

        return misspellings;
    }

    // Whether an element inside a paragraph does not consist of normal words.
    private bool IsExcluded(Node node, Element block)
    {
        for (var current = node.ParentElement; current is not null && current != block; current = current.ParentElement)
        {
            if (IsExcluded(current))
            {
                return true;
            }
        }

        return false;
    }
}
