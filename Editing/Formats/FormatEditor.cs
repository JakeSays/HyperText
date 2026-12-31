using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Tables;

namespace HyperText.Editing.Formats;

// Changes the look of characters. Only text that does not have it yet changes, judged by its
// computed style.
internal sealed class FormatEditor
{
    private readonly EditSession _session;

    private ContentTree Tree => _session.Tree;

    public FormatEditor(EditSession session)
    {
        _session = session;
    }

    // Sets a format for the selected text, or removes the format if the value is null. The
    // selection stays.
    public void Apply(CharacterFormat format, string? value)
    {
        if (_session.IsCollapsed)
        {
            _session.Pending.Set(_session.Start, format, value);
            return;
        }

        var leaves = SeparateSelection();
        if (leaves.Count > 0)
        {
            Apply(format, value, leaves);
            Complete(leaves);
        }
    }

    // Removes all formats of the selected text, so that only its paragraph decides about the look.
    public void Clear()
    {
        if (_session.IsCollapsed)
        {
            var caret = _session.Start;
            var container = _session.FindLink(_session.FindContainer()) ?? Tree.FindBlock(caret.Node);
            foreach (var format in CharacterFormats.All)
            {
                _session.Pending.Set(caret, format, format.FindValueIn(Tree, container));
            }

            return;
        }

        var leaves = SeparateSelection();
        if (leaves.Count == 0)
        {
            return;
        }

        foreach (var format in CharacterFormats.All)
        {
            RemoveSetters(format, leaves, null, true);
        }

        RemoveSetters(SourceCodeFormat.Instance, leaves);
        ResetLinks(leaves);
        Complete(leaves);
    }

    // The links around some leaves get the usual look of a link, unless they also contain other
    // text.
    private void ResetLinks(List<Node> leaves)
    {
        var selected = new HashSet<Node>(leaves);
        var known = new HashSet<Element>();
        foreach (var leaf in leaves)
        {
            if (_session.FindLink(leaf) is { } link && known.Add(link) && !HasOtherText(link, selected))
            {
                DecorationFormat.Reset(link);
            }
        }
    }

    private bool HasOtherText(Element element, HashSet<Node> leaves)
    {
        foreach (var node in element.Descendants)
        {
            if (Tree.Classify(node) is ContentKind.Text && !leaves.Contains(node))
            {
                return true;
            }
        }

        return false;
    }

    // Applies a format to some texts, which have to be selected completely.
    public void Apply(CharacterFormat format, string? value, List<Node> leaves)
    {
        var normalValue = format.Normalize(value);
        RemoveSetters(format, FindOthers(format, normalValue, leaves), leaves);
        Wrap(format, value, FindOthers(format, normalValue, leaves));
    }

    // The leaves that do not have a value yet
    private List<Node> FindOthers(CharacterFormat format, string? value, List<Node> leaves)
    {
        return leaves.FindAll(leaf => Accepts(format, leaf) && format.FindValue(Tree, leaf) != value);
    }

    private static bool Accepts(CharacterFormat format, Node leaf)
    {
        return leaf is Text || format.IncludesSymbols;
    }

    // Splits the texts at the ends of the selection, so that it consists of whole texts.
    private List<Node> SeparateSelection()
    {
        if (_session.FindCells() is not null)
        {
            return _session.FindSelectedLeaves();
        }

        using var range = _session.Document.CreateRange();
        range.SetEnd(_session.End.Node, _session.End.Offset);
        range.SetStart(_session.Start.Node, _session.Start.Offset);
        if (_session.Paragraphs.FindVisible(range.End) is { } last)
        {
            _session.Spaces.RemoveInvisibleSpaces(last);
        }

        if (_session.Paragraphs.FindVisible(range.Start) is { } first)
        {
            _session.Spaces.RemoveInvisibleSpaces(first);
        }

        if (range.End is { Node: Text endText } && range.End.Offset > 0 && range.End.Offset < endText.Length)
        {
            endText.SplitText(range.End.Offset);
        }

        if (range.Start is { Node: Text startText } && range.Start.Offset > 0 && range.Start.Offset < startText.Length)
        {
            var isSame = range.End.Node == startText;
            var rest = startText.SplitText(range.Start.Offset);
            range.SetStart(rest, 0);
            if (isSame)
            {
                range.SetEnd(rest, rest.Length);
            }
        }

        _session.Select(range.Start, range.End);
        return _session.Paragraphs.FindLeaves(_session.Start, _session.End);
    }

    // Removes the format from the elements around some texts. The rest of the content of these
    // elements keeps its look, except for the selected leaves. The usual look of an element can
    // stay.
    private void RemoveSetters(CharacterFormat format, List<Node> leaves, List<Node>? selectedLeaves = null, bool keepsUsualLook = false)
    {
        var setters = new List<Element>();
        foreach (var leaf in leaves)
        {
            if (Accepts(format, leaf))
            {
                AddSetters(format, leaf, setters);
            }
        }

        if (keepsUsualLook)
        {
            setters.RemoveAll(format.IsUsual);
        }

        var selected = new HashSet<Node>(selectedLeaves ?? leaves);
        var others = new List<FormattedLeaf>();
        var known = new HashSet<Node>();
        foreach (var setter in setters)
        {
            foreach (var node in setter.Descendants)
            {
                var isOther = Tree.Classify(node) is ContentKind.Text or ContentKind.Symbol
                    && !selected.Contains(node)
                    && Accepts(format, node)
                    && known.Add(node);
                if (isOther)
                {
                    others.Add(new FormattedLeaf(node, format.FindExactValue(Tree, node)));
                }
            }
        }

        var otherFormats = FindOtherFormats(format, setters);
        foreach (var setter in setters)
        {
            format.RemoveFrom(Tree, setter);
            Simplify(format, setter);
        }

        RestoreValues(format, others);
        foreach (var (otherFormat, values) in otherFormats)
        {
            RestoreValues(otherFormat, values);
            SwitchOff(otherFormat, values);
        }
    }

    // Removes a format from the elements around leaves that did not have it before.
    private void SwitchOff(CharacterFormat format, List<FormattedLeaf> leaves)
    {
        var setters = new List<Element>();
        foreach (var leaf in leaves)
        {
            if (leaf.Value is null && format.FindValue(Tree, leaf.Leaf) is not null)
            {
                AddSetters(format, leaf.Leaf, setters);
            }
        }

        setters.ForEach(setter => format.RemoveFrom(Tree, setter));
    }

    // A style sheet can also set other formats for the elements that disappear, or for those that
    // replace them.
    private Dictionary<CharacterFormat, List<FormattedLeaf>> FindOtherFormats(CharacterFormat format, List<Element> setters)
    {
        var values = new Dictionary<CharacterFormat, List<FormattedLeaf>>();
        if (setters.Count == 0 || !Tree.HasStyleSheets())
        {
            return values;
        }

        var leaves = new HashSet<Node>();
        foreach (var setter in setters)
        {
            foreach (var node in setter.Descendants)
            {
                if (Tree.Classify(node) is ContentKind.Text)
                {
                    leaves.Add(node);
                }
            }
        }

        foreach (var other in CharacterFormats.All)
        {
            if (other != format)
            {
                values.Add(other, [.. leaves.Select(leaf => new FormattedLeaf(leaf, other.FindExactValue(Tree, leaf)))]);
            }
        }

        return values;
    }

    // Texts with the same value get their elements together.
    private void RestoreValues(CharacterFormat format, List<FormattedLeaf> leaves)
    {
        var index = 0;
        while (index < leaves.Count)
        {
            var value = leaves[index].Value;
            var group = new List<Node>();
            while (index < leaves.Count && leaves[index].Value == value)
            {
                group.Add(leaves[index].Leaf);
                index++;
            }

            Wrap(format, value, group.FindAll(leaf => Accepts(format, leaf) && format.FindExactValue(Tree, leaf) != value));
        }
    }

    private void AddSetters(CharacterFormat format, Node leaf, List<Element> setters)
    {
        for (var element = leaf.ParentElement; element is not null && element != _session.Root; element = element.ParentElement)
        {
            if (!format.IncludesBlocks && Tree.Classify(element) is not ContentKind.Inline)
            {
                return;
            }

            if (format.IsSetBy(Tree, element) && !setters.Contains(element))
            {
                setters.Add(element);
            }
        }
    }

    // Removes an element whose only purpose was the format.
    private void Simplify(CharacterFormat format, Element element)
    {
        if (element.ParentElement is PreformattedElement parent)
        {
            _session.ProtectLater(parent);
        }

        if (format.IsPurpose(element))
        {
            if (!element.HasAttributes)
            {
                StructureEditor.Unwrap(element);
                return;
            }

            // The other attributes still have an effect.
            var hasFont = InheritedFormat.Font.FindValueIn(Tree, element) is not null;
            var replacement = element.Document.CreateElement(HtmlTag.Span);
            foreach (var attribute in element.Attributes.Entries)
            {
                replacement.SetAttribute(attribute.Name, attribute.Value);
            }

            element.Parent!.InsertBefore(replacement, element);
            while (element.FirstChild is { } child)
            {
                replacement.AppendChild(child);
            }

            element.Remove();
            if (!hasFont)
            {
                // A rule of a style sheet can set a font for the new element, and only this element
                // itself can prevent that.
                InheritedFormat.Font.Complete(Tree, replacement, null);
            }
        }
        else if (element is SpanElement or FontElement && !element.HasAttributes)
        {
            StructureEditor.Unwrap(element);
        }
    }

    // Puts new elements around some texts, with as few of them as possible.
    private void Wrap(CharacterFormat format, string? value, List<Node> leaves)
    {
        var remaining = new HashSet<Node>(leaves);
        foreach (var leaf in leaves)
        {
            if (!remaining.Contains(leaf))
            {
                continue;
            }

            if (format.CreateWrapper(_session.Document, value) is not { } wrapper)
            {
                return;
            }

            var first = FindWholeNode(format, leaf, remaining);
            var nodes = new List<Node> { first };
            while (nodes[^1].NextSibling is { } next && IsWhole(format, next, remaining))
            {
                nodes.Add(next);
            }

            foreach (var node in nodes)
            {
                RemoveLeaves(node, remaining);
            }

            var sizes = FindInnerSizes(format, nodes);
            StructureEditor.Wrap(wrapper, nodes);
            if (Tree.HasRules(wrapper))
            {
                KeepOthers(format, wrapper);
                RestoreInnerSizes(sizes);
            }

            format.Complete(Tree, wrapper, value);
        }
    }

    // The usual size depends on the font. It is smaller in preformatted text, so a new element can
    // also change the size of texts that are in another font there. The result is empty for
    // messages that do not have rules, because only a rule leads to this.
    private List<FormattedLeaf> FindInnerSizes(CharacterFormat format, List<Node> nodes)
    {
        var sizes = new List<FormattedLeaf>();
        if (format == InheritedFormat.Size || !Tree.HasStyleSheets())
        {
            return sizes;
        }

        foreach (var node in nodes)
        {
            if (node is not ContainerNode container)
            {
                continue;
            }

            foreach (var descendant in container.Descendants)
            {
                if (Tree.Classify(descendant) is ContentKind.Text)
                {
                    sizes.Add(new FormattedLeaf(descendant, InheritedFormat.Size.FindValue(Tree, descendant)));
                }
            }
        }

        return sizes;
    }

    private void RestoreInnerSizes(List<FormattedLeaf> sizes)
    {
        foreach (var size in sizes)
        {
            if (InheritedFormat.Size.FindValue(Tree, size.Leaf) != size.Value)
            {
                InheritedFormat.Size.Complete(Tree, size.Leaf.ParentElement!, size.Value);
            }
        }
    }

    // A rule of a style sheet can apply to a new element and also change its other formats.
    private void KeepOthers(CharacterFormat format, Element wrapper)
    {
        foreach (var other in CharacterFormats.All)
        {
            var value = other.FindValueIn(Tree, wrapper.ParentElement!);
            if (other == format || other.FindValueIn(Tree, wrapper) == value)
            {
                continue;
            }

            if (value is null)
            {
                other.RemoveFrom(Tree, wrapper);
            }

            other.Complete(Tree, wrapper, value);
        }
    }

    // The outermost inline element whose texts all belong to the set, or the text itself
    private Node FindWholeNode(CharacterFormat format, Node leaf, HashSet<Node> leaves)
    {
        var node = leaf;
        while (node.Parent is Element parent && parent != _session.Root && IsWhole(format, parent, leaves))
        {
            node = parent;
        }

        return node;
    }

    private bool IsWhole(CharacterFormat format, Node node, HashSet<Node> leaves)
    {
        if (leaves.Contains(node))
        {
            return true;
        }

        if (node is not Element element || Tree.Classify(element) is not ContentKind.Inline || !format.CanBeInside(Tree, element))
        {
            return false;
        }

        var hasLeaf = false;
        foreach (var descendant in element.Descendants)
        {
            switch (Tree.Classify(descendant))
            {
                case ContentKind.Text:
                case ContentKind.Symbol when format.IncludesSymbols:
                    if (!leaves.Contains(descendant))
                    {
                        return false;
                    }

                    hasLeaf = true;
                    break;
                case ContentKind.Inline:
                    if (!format.CanBeInside(Tree, (Element)descendant))
                    {
                        return false;
                    }

                    break;
                case ContentKind.LineBreak:
                case ContentKind.BlockSymbol:
                case ContentKind.Block:
                    return false;
                case ContentKind.Hidden:
                case ContentKind.Symbol:
                    break;
                default:
                    throw new InvalidOperationException("The kind of the content is not defined.");
            }
        }

        return hasLeaf;
    }

    private static void RemoveLeaves(Node node, HashSet<Node> leaves)
    {
        leaves.Remove(node);
        if (node is ContainerNode container)
        {
            foreach (var descendant in container.Descendants)
            {
                leaves.Remove(descendant);
            }
        }
    }

    // Joins equal neighbors, and selects the same text again.
    private void Complete(List<Node> leaves)
    {
        var range = _session.FindCells();
        var oldStart = _session.Start;
        var oldEnd = _session.End;
        var first = leaves[0];
        var last = leaves[^1];
        var lastLength = Paragraph.GetLength(last);
        var joiner = new NeighborJoiner(Tree);
        foreach (var leaf in leaves)
        {
            if (leaf.Parent is not null)
            {
                joiner.Join(leaf);
            }
        }

        if (range is not null)
        {
            _session.SelectCells(range);
            return;
        }

        var start = first is Text
            ? joiner.FindNewPosition(new DomPosition(first, 0))
            : DomPosition.GetBefore(first);
        var end = last is Text
            ? joiner.FindNewPosition(new DomPosition(last, lastLength))
            : DomPosition.GetAfter(last);
        _session.Select(start, end);
        if (_session.FindCells() is { } cells)
        {
            // One end was outside of the table, and has to stay there. Otherwise, more cells would
            // be selected than before. The texts with the ends can be parts of others now.
            var outerStart = joiner.FindNewPosition(oldStart);
            var outerEnd = joiner.FindNewPosition(oldEnd);
            var newStart = IsOutside(cells, outerStart)
                ? outerStart
                : start;
            var newEnd = IsOutside(cells, outerEnd)
                ? outerEnd
                : end;
            _session.Select(newStart, newEnd);
        }
    }

    // An element that disappeared was beside a changed text, so a place in it does not count.
    private bool IsOutside(CellRange cells, DomPosition position)
    {
        return _session.Root.Contains(position.Node) && !cells.Contains(position.Node);
    }

    private readonly struct FormattedLeaf
    {
        public Node Leaf { get; }

        public string? Value { get; }

        public FormattedLeaf(Node leaf, string? value)
        {
            Leaf = leaf;
            Value = value;
        }
    }
}
