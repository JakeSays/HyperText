using System.Collections.Generic;
using HyperText.Css;
using HyperText.Dom;

namespace HyperText.Editing.Content;

// Keeps the spaces of a paragraph visible. HTML removes spaces at the ends of a line and beside each other, which would confuse
// every command that counts characters.
internal sealed class SpaceEditor
{
    private const char Space = ' ';
    private const char NoBreakSpace = '\u00A0';
    private const char LineBreak = '\n';

    private readonly ContentTree _tree;

    public SpaceEditor(ContentTree tree)
    {
        _tree = tree;
    }

    // Removes all characters that the layout ignores, so that every remaining one is visible. The result is the same paragraph,
    // and it does not contain empty texts.
    public Paragraph RemoveInvisibleSpaces(Paragraph paragraph)
    {
        // The last space, which disappears if the line ends after it.
        Text? spaceNode = null;
        var spaceOffset = 0;
        var isAfterSpace = true;
        foreach (var leaf in paragraph.Leaves)
        {
            if (leaf is not Text text || !_tree.CollapsesSpaces(text))
            {
                isAfterSpace &= Paragraph.GetLength(leaf) == 0;
                spaceNode = null;
                continue;
            }

            var keepsBreaks = _tree.GetStyle(text).Text.WhiteSpaceCollapse is CssValueKeyword.PreserveBreaks;
            var i = 0;
            while (i < text.Length)
            {
                var character = text.Data[i];
                if (keepsBreaks && character == LineBreak)
                {
                    if (spaceNode is not null)
                    {
                        spaceNode.DeleteText(spaceOffset, 1);
                        i -= spaceNode == text
                            ? 1
                            : 0;
                    }

                    spaceNode = null;
                    isAfterSpace = true;
                }
                else if (!AsciiWhiteSpace.Contains(character))
                {
                    spaceNode = null;
                    isAfterSpace = false;
                }
                else if (isAfterSpace)
                {
                    text.DeleteText(i, CountSpaces(text, i, keepsBreaks));
                    continue;
                }
                else
                {
                    if (character != Space)
                    {
                        ReplaceCharacter(text, i, Space);
                    }

                    spaceNode = text;
                    spaceOffset = i;
                    isAfterSpace = true;
                }

                i++;
            }
        }

        spaceNode?.DeleteText(spaceOffset, 1);
        return RemoveEmptyTexts(paragraph);
    }

    // Exchanges spaces that would disappear for ones that do not.
    public void Balance(Paragraph paragraph)
    {
        Balance(paragraph, -1, -1);
    }

    // The same after a change of some characters. Beside these, it also does the opposite, so that lines can still wrap at the
    // spaces that the user has typed.
    public void Balance(Paragraph paragraph, int changeStart, int changeEnd)
    {
        var characters = new List<char>();
        foreach (var leaf in paragraph.Leaves)
        {
            if (leaf is Text text && _tree.CollapsesSpaces(text))
            {
                characters.AddRange(text.Data);
                continue;
            }

            for (var i = 0; i < Paragraph.GetLength(leaf); i++)
            {
                characters.Add(Paragraph.Symbol);
            }
        }

        var balanced = Balance(characters, changeStart, changeEnd);
        var index = 0;
        foreach (var leaf in paragraph.Leaves)
        {
            var length = Paragraph.GetLength(leaf);
            for (var i = 0; i < length; i++)
            {
                if (leaf is Text text && balanced[index + i] != characters[index + i])
                {
                    ReplaceCharacter(text, i, balanced[index + i]);
                }
            }

            index += length;
        }
    }

    private static List<char> Balance(List<char> characters, int changeStart, int changeEnd)
    {
        var result = new List<char>(characters);
        var start = 0;
        while (start < characters.Count)
        {
            if (!IsSpace(characters[start]))
            {
                start++;
                continue;
            }

            var end = start;
            while (end < characters.Count && IsSpace(characters[end]))
            {
                end++;
            }

            var isBesideChange = changeEnd >= start && changeStart <= end;
            var startsLine = start == 0 || characters[start - 1] == LineBreak;
            var endsLine = end == characters.Count || characters[end] == LineBreak;
            for (var i = start; i < end; i++)
            {
                var isInvisible = (i == start && startsLine) || (i == end - 1 && endsLine) || (i > start && result[i - 1] == Space);
                if (isInvisible)
                {
                    result[i] = NoBreakSpace;
                }
                else if (isBesideChange)
                {
                    result[i] = Space;
                }
            }

            start = end;
        }

        return result;
    }

    private static bool IsSpace(char character)
    {
        return character is Space or NoBreakSpace;
    }

    private static int CountSpaces(Text text, int start, bool keepsBreaks)
    {
        var end = start;
        while (end < text.Length && AsciiWhiteSpace.Contains(text.Data[end]) && !(keepsBreaks && text.Data[end] == LineBreak))
        {
            end++;
        }

        return end - start;
    }

    // In this order, positions beside the character stay where they are.
    public static void ReplaceCharacter(Text text, int offset, char character)
    {
        text.InsertText(offset, character.ToString());
        text.DeleteText(offset + 1, 1);
    }

    private static Paragraph RemoveEmptyTexts(Paragraph paragraph)
    {
        var leaves = new List<Node>();
        foreach (var leaf in paragraph.Leaves)
        {
            if (Paragraph.GetLength(leaf) == 0)
            {
                leaf.Remove();
            }
            else
            {
                leaves.Add(leaf);
            }
        }

        return new Paragraph(paragraph.Block, leaves, paragraph.Break, paragraph.IsVisible, leaves.Count == 0);
    }
}
