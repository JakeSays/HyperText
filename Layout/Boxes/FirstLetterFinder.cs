using System;
using System.Globalization;
using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Dom.Elements;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;

namespace HyperText.Layout.Boxes;

// Finds the text with the first letter of a block, for "::first-letter". See
// https://drafts.csswg.org/css-pseudo-4/#first-letter-pseudo.
internal struct FirstLetterFinder
{
    private const char NoBreakSpace = '\u00A0';
    private const char IdeographicSpace = '\u3000';

    private LeadingPunctuation _state;

    // The text with the letter. If the punctuation marks before the letter are in an earlier text,
    // only that one counts, as in Chrome.
    private LayoutText? _text;

    // The number of characters that belong to the letter
    private int _length;

    // Returns null if the block does not start with a letter.
    public static LayoutText? Find(LayoutBlock block, out int length)
    {
        length = 0;
        if (!FirstLineStyles.Supports(block) || FindFirstLineBlock(block) is not { } lines)
        {
            return null;
        }

        var finder = default(FirstLetterFinder);
        finder.Search(lines);
        length = finder._length;
        return finder._state is LeadingPunctuation.Finished && length > 0
            ? finder._text
            : null;
    }

    // The block with the lines. The result is null if a table or the like is before them. An inner
    // block can already have a first letter of its own. Then, the outer one does not get another.
    private static LayoutBlock? FindFirstLineBlock(LayoutBlock block)
    {
        var current = block;
        while (!current.HasInlineChildren)
        {
            var first = current.Children.Find(static child => !FirstLineStyles.IsSkipped(child) && !IsMarkerLine(child));
            var canContinue = first is LayoutBlock { HasFirstLetter: false, IsInlineLevel: false, Source: not ButtonElement } inner
                && FirstLineStyles.Supports(inner);
            if (!canContinue)
            {
                return null;
            }

            current = (LayoutBlock)first!;
        }

        return current.HasFirstLetter
            ? null
            : current;
    }

    // Whether the node is a line with nothing but the marker of a list item. The text of the item
    // is in another block after it.
    private static bool IsMarkerLine(LayoutNode node)
    {
        return node is LayoutBlock { IsAnonymousBlock: true, Children: [LayoutInline { PseudoElement: CssPseudoElement.Marker }] };
    }

    private static bool IsLeadingPunctuation(UnicodeCategory category)
    {
        return category is UnicodeCategory.DashPunctuation or UnicodeCategory.OpenPunctuation || IsTrailingPunctuation(category);
    }

    private static bool IsTrailingPunctuation(UnicodeCategory category)
    {
        return category is
            UnicodeCategory.ConnectorPunctuation or
            UnicodeCategory.ClosePunctuation or
            UnicodeCategory.InitialQuotePunctuation or
            UnicodeCategory.FinalQuotePunctuation or
            UnicodeCategory.OtherPunctuation;
    }

    private static bool IsSpaceBetween(string text, int index)
    {
        return text[index] != IdeographicSpace && char.GetUnicodeCategory(text, index) is UnicodeCategory.SpaceSeparator;
    }

    // Spaces that separate words end the search for punctuation marks after the letter.
    private static bool IsSpaceAfterLetter(string text, int index)
    {
        return text[index] is not ' ' and not NoBreakSpace && IsSpaceBetween(text, index);
    }

    private static bool IsSpace(char character, bool preservesBreaks)
    {
        const char NarrowNoBreakSpace = '\u202F';
        if (character is '\n' or '\r')
        {
            return !preservesBreaks;
        }

        return character is ' ' or '\t' or '\v' or '\f'
            || (character != NarrowNoBreakSpace && char.GetUnicodeCategory(character) is UnicodeCategory.SpaceSeparator or UnicodeCategory.LineSeparator);
    }

    private static int GetLetterLength(string text, int index)
    {
        return TextElements.FindLength(text.AsSpan(index));
    }

    // Returns false if the search is over.
    private bool Search(LayoutContainer container)
    {
        foreach (var child in container.Children)
        {
            if (child is LayoutListMarker or { IsFloatingOrAbsolute: true } or LayoutInline { PseudoElement: CssPseudoElement.Marker })
            {
                continue;
            }

            var continues = child switch
            {
                LayoutInline inline => Search(inline),
                LayoutText text => Search(text),
                _ => false,
            };
            if (!continues)
            {
                return false;
            }
        }

        return true;
    }

    private bool Search(LayoutText node)
    {
        if (node.Kind is not LayoutTextKind.Text || node.Style.Text.WebkitTextSecurity is not CssValueKeyword.None)
        {
            _state = LeadingPunctuation.Finished;
            _length = 0;
            return false;
        }

        var length = FindLength(node.Text, node.Style.PreservesBreaks);
        if (length > 0 && _text is null)
        {
            _text = node;
            _length = length;
        }
        else if (length == 0 && _state is LeadingPunctuation.Finished)
        {
            // Something else follows the punctuation marks.
            _length = 0;
        }

        return _state is not LeadingPunctuation.Finished;
    }

    // The number of characters in this text that belong to the letter, with everything before it
    private int FindLength(string text, bool preservesBreaks)
    {
        var length = 0;
        if (_state is LeadingPunctuation.NotStarted)
        {
            while (length < text.Length && IsSpace(text[length], preservesBreaks))
            {
                length++;
            }

            if (length == text.Length)
            {
                return 0;
            }
        }

        while (length < text.Length && (IsLeadingPunctuation(char.GetUnicodeCategory(text, length))
            || (_state is LeadingPunctuation.Started && IsSpaceBetween(text, length))))
        {
            length += GetLetterLength(text, length);
            _state = LeadingPunctuation.Started;
        }

        if (length == text.Length)
        {
            // The letter can be in the next text.
            return length;
        }

        _state = LeadingPunctuation.Finished;
        if (IsSpace(text[length], preservesBreaks) || text[length] is '\n' or '\r')
        {
            return 0;
        }

        length += GetLetterLength(text, length);
        var end = length;
        while (end < text.Length)
        {
            var isPunctuation = IsTrailingPunctuation(char.GetUnicodeCategory(text, end));
            if (!isPunctuation && !IsSpaceAfterLetter(text, end))
            {
                break;
            }

            end += GetLetterLength(text, end);
            if (isPunctuation)
            {
                length = end;
            }
        }

        return length;
    }
}
