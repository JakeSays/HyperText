using System.Collections.Generic;
using System.Text;
using HyperText.Css;
using HyperText.Dom;
using Text = HyperText.Dom.Text;

namespace HyperText.Editing.Content;

// The characters of a paragraph that the user sees. Spaces that disappear in the layout are left
// out. In contrast to the editor of spaces, this does not change the document.
internal sealed class VisibleText
{
    private const char Space = ' ';
    private const char LineBreak = '\n';

    private readonly Paragraph _paragraph;

    // The node of each character, and its place there
    private readonly List<DomPosition> _origins = [];

    // Every character is a single one here, for example also a line break that counts as a space.
    public string Characters { get; }

    public VisibleText(ContentTree tree, Paragraph paragraph)
    {
        _paragraph = paragraph;
        var characters = new StringBuilder();
        var isAfterSpace = true;
        var endsWithSpace = false;
        foreach (var leaf in paragraph.Leaves)
        {
            if (leaf is not Text text)
            {
                characters.Append(Paragraph.Symbol);
                _origins.Add(new DomPosition(leaf, 0));
                isAfterSpace = false;
                endsWithSpace = false;
                continue;
            }

            var collapses = tree.CollapsesSpaces(text);
            var keepsBreaks = collapses && tree.GetStyle(text).Text.WhiteSpaceCollapse is CssValueKeyword.PreserveBreaks;
            for (var i = 0; i < text.Length; i++)
            {
                var character = text.Data[i];
                var isSpace = collapses && AsciiWhiteSpace.Contains(character) && !(keepsBreaks && character == LineBreak);
                if (isSpace && isAfterSpace)
                {
                    continue;
                }

                if (keepsBreaks && character == LineBreak && endsWithSpace)
                {
                    RemoveLast(characters);
                }

                var visibleCharacter = isSpace
                    ? Space
                    : character;
                characters.Append(visibleCharacter);
                _origins.Add(new DomPosition(text, i));
                endsWithSpace = isSpace;
                isAfterSpace = isSpace || (keepsBreaks && character == LineBreak);
            }
        }

        if (endsWithSpace)
        {
            RemoveLast(characters);
        }

        Characters = characters.ToString();
    }

    // The number of characters before a position
    public int FindIndex(DomPosition position)
    {
        var low = 0;
        var high = _origins.Count;
        while (low < high)
        {
            var middle = low + ((high - low) / 2);
            if (FindStart(middle).CompareTo(position) < 0)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    // The position after some characters. As usual, it is in the text before the place, if there is
    // one.
    public DomPosition FindPosition(int index)
    {
        if (_origins.Count == 0)
        {
            return _paragraph.Start;
        }

        if (index == 0)
        {
            return FindStart(0);
        }

        var origin = _origins[index - 1];
        if (origin.Node is Text)
        {
            return new DomPosition(origin.Node, origin.Offset + 1);
        }

        return index < _origins.Count && _origins[index].Node is Text
            ? _origins[index]
            : DomPosition.GetAfter(origin.Node);
    }

    // The position directly before a character
    public DomPosition FindStart(int index)
    {
        var origin = _origins[index];
        return origin.Node is Text
            ? origin
            : DomPosition.GetBefore(origin.Node);
    }

    // The node with a character
    public Node GetNode(int index)
    {
        return _origins[index].Node;
    }

    private void RemoveLast(StringBuilder characters)
    {
        characters.Length--;
        _origins.RemoveAt(_origins.Count - 1);
    }
}
