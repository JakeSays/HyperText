using System;
using System.Collections.Generic;
using System.Text;
using HyperText.Dom;
using HyperText.Layout.Forms;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;

namespace HyperText.Controls.Accessibility;

// Everything that a screen reader can find on a page.
internal sealed class AccessibleTree
{
    // A word can end here with a hyphen, but usually nobody sees it. The builder also uses it for
    // elements that only have a label.
    public const char SoftHyphen = '\u00AD';

    private const char LineBreak = '\n';

    // The text of the page, with a line break between blocks
    private readonly string _text;

    // The content of elements that others can refer to, for example labels
    private readonly Dictionary<Element, ContentRange> _contents;

    // In the order of the text, with outer ranges before the ones inside of them
    private readonly List<LabeledRange> _labels;

    public AccessibleElement Root { get; }

    public PageAreas Areas { get; }

    // The words that form fields contain in addition to the content of the message
    public FieldTexts Texts { get; }

    public AccessibleTree(
        AccessibleElement root,
        PageAreas areas,
        FieldTexts texts,
        string text,
        Dictionary<Element, ContentRange> contents,
        List<LabeledRange> labels)
    {
        Root = root;
        Areas = areas;
        Texts = texts;
        _text = text;
        _contents = contents;
        _labels = labels;
        _labels.Sort();
    }

    // The text in a part of the page, with a single space in place of all white space
    public string GetText(TextRange range)
    {
        return Clean(_text.AsSpan(range.Start..range.End), false);
    }

    // The same, but the line breaks between blocks stay.
    public string GetLines(TextRange range)
    {
        return Clean(_text.AsSpan(range.Start..range.End), true);
    }

    // The name that an element gets from its content. Labels in it replace the text of their
    // elements.
    public string GetName(ContentRange content)
    {
        var range = content.Characters;
        var name = new StringBuilder();
        var position = range.Start;
        for (var i = FindFirstLabel(range.Start); i < _labels.Count && _labels[i].Characters.Start < range.End; i++)
        {
            var characters = _labels[i].Characters;
            if (_labels[i].Index < content.LabelCount && characters.Start >= position && characters.End <= range.End)
            {
                name.Append(_text.AsSpan(position..characters.Start)).Append(' ').Append(_labels[i].Label).Append(' ');
                position = characters.End;
            }
        }

        if (name.Length == 0)
        {
            return GetText(range);
        }

        name.Append(_text.AsSpan(position..range.End));
        return Clean(name.ToString(), false);
    }

    // The name that an element supplies for another one that refers to it. This also works for
    // hidden elements.
    public string GetReferencedName(Element element)
    {
        return _contents.TryGetValue(element, out var content)
            ? GetName(content)
            : Clean(element.TextContent, false);
    }

    // The text of a label. The label can be around its field, but the value of the field does not
    // belong to the name.
    public string GetLabelText(Element label, Element field)
    {
        if (!_contents.TryGetValue(label, out var content)
            || !_contents.TryGetValue(field, out var fieldContent)
            || fieldContent.Characters.Start < content.Characters.Start
            || fieldContent.Characters.End > content.Characters.End)
        {
            return GetReferencedName(label);
        }

        var start = GetName(new ContentRange(new TextRange(content.Characters.Start, fieldContent.Characters.Start), content.LabelCount));
        var end = GetName(new ContentRange(new TextRange(fieldContent.Characters.End, content.Characters.End), content.LabelCount));
        return start.Length > 0 && end.Length > 0
            ? $"{start} {end}"
            : start + end;
    }

    // The place on the page, or null if the element does not have one
    public PaintRect? FindArea(AccessibleElement element)
    {
        if (element.Box is { } box)
        {
            return Areas.Find(box);
        }

        PaintRect? area = null;
        foreach (var piece in element.Pieces)
        {
            area = PageAreas.Unite(area, Areas.FindText(piece));
        }

        // The children determine the place of an element with "display: contents".
        foreach (var child in element.Children)
        {
            area = PageAreas.Unite(area, FindArea(child));
        }

        return area;
    }

    // Whether a text only consists of characters that nobody can see or hear. Many messages contain
    // long rows of them.
    public static bool IsBlank(ReadOnlySpan<char> text)
    {
        foreach (var character in text)
        {
            if (!char.IsWhiteSpace(character) && !IsInvisible(character))
            {
                return false;
            }
        }

        return true;
    }

    private int FindFirstLabel(int start)
    {
        var low = 0;
        var high = _labels.Count;
        while (low < high)
        {
            var middle = low + ((high - low) / 2);
            if (_labels[middle].Characters.Start < start)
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

    private static string Clean(ReadOnlySpan<char> text, bool keepsLines)
    {
        var result = new StringBuilder(text.Length);
        char? space = null;
        foreach (var character in text)
        {
            if (char.IsWhiteSpace(character))
            {
                space = keepsLines && (character is LineBreak || space is LineBreak)
                    ? LineBreak
                    : ' ';
            }
            else if (!IsSuperfluous(character))
            {
                if (space is { } separator && result.Length > 0)
                {
                    result.Append(separator);
                }

                space = null;
                result.Append(character);
            }
        }

        // Some of the invisible characters connect letters, so only those at the end are
        // superfluous.
        var length = result.Length;
        while (length > 0 && (IsInvisible(result[length - 1]) || char.IsWhiteSpace(result[length - 1])))
        {
            length--;
        }

        return result.ToString(0, length);
    }

    // Hyphens inside of words, and characters that change the direction. The layout adds many of
    // the latter.
    private static bool IsSuperfluous(char character)
    {
        return character is SoftHyphen or (>= '\u202A' and <= '\u202E') or (>= '\u2066' and <= '\u2069');
    }

    private static bool IsInvisible(char character)
    {
        const char ArabicLetterMark = '\u061C';
        const char CombiningGraphemeJoiner = '\u034F';
        const char ByteOrderMark = '\uFEFF';
        return IsSuperfluous(character)
            || character is ArabicLetterMark or CombiningGraphemeJoiner or ByteOrderMark
                or (>= '\u200B' and <= '\u200F')
                or (>= '\u2060' and <= '\u206F');
    }
}
