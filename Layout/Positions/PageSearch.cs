using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HyperText.Layout.Boxes;
using HyperText.Layout.Inline;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;

namespace HyperText.Layout.Positions;

// Searches the visible text of a page. A match can go through several elements, but never from one
// block to the next.
internal static class PageSearch
{
    private const char NoBreakSpace = '\u00A0';

    // Accents and different forms of the same letter do not matter.
    private const CompareOptions LooseOptions = CompareOptions.IgnoreCase
        | CompareOptions.IgnoreNonSpace
        | CompareOptions.IgnoreKanaType
        | CompareOptions.IgnoreWidth;

    // The matches in the order of the document. The culture decides which letters are equal.
    public static List<PageMatch> Find(PageText text, string searchedText, bool matchesCase, CultureInfo culture)
    {
        var matches = new List<PageMatch>();
        var words = Simplify(searchedText);
        if (words.Length == 0)
        {
            return matches;
        }

        var options = matchesCase
            ? CompareOptions.None
            : LooseOptions;
        var knownBlocks = new HashSet<LayoutBlock>();
        for (var i = 0; i < text.Parts.Count; i++)
        {
            if (text.Parts[i].Content is { } content && knownBlocks.Add(content.Block) && !IsClipped(text, content.Block))
            {
                AddMatches(matches, content, i, text.FindDrawing(content.Block), words, options, culture.CompareInfo);
            }
        }

        return matches;
    }

    // Replaces characters that the keyboard does not have, even if the case matters. The length
    // stays the same. The rules of the system for equal letters differ here, for example between
    // versions of Windows.
    private static string Simplify(string text)
    {
        const char LeftSingleQuote = '\u2018';
        const char RightSingleQuote = '\u2019';
        const char LeftDoubleQuote = '\u201C';
        const char RightDoubleQuote = '\u201D';
        const char HebrewSingleQuote = '\u05F3';
        const char HebrewDoubleQuote = '\u05F4';
        return text
            .Replace(NoBreakSpace, ' ')
            .Replace(LeftSingleQuote, '\'')
            .Replace(RightSingleQuote, '\'')
            .Replace(HebrewSingleQuote, '\'')
            .Replace(LeftDoubleQuote, '"')
            .Replace(RightDoubleQuote, '"')
            .Replace(HebrewDoubleQuote, '"');
    }

    // Whether a box around the text cuts it off completely. Many newsletters contain a preview of
    // the message in such a box.
    private static bool IsClipped(PageText text, LayoutBlock block)
    {
        for (LayoutNode? box = block; box is not null; box = box.Parent ?? text.FindDrawing(box))
        {
            if (text.IsClosed(box))
            {
                return true;
            }

            if (box.IsAbsolute)
            {
                return false;
            }
        }

        return false;
    }

    private static void AddMatches(
        List<PageMatch> matches,
        InlineContent content,
        int part,
        LayoutNode? drawing,
        string words,
        CompareOptions options,
        CompareInfo rules)
    {
        var origins = new List<int>();
        var text = Simplify(FindVisibleText(content, origins));
        var start = 0;
        while (start < text.Length)
        {
            var index = rules.IndexOf(text.AsSpan(start), words, options, out var length);
            if (index < 0 || length == 0)
            {
                return;
            }

            var first = start + index;
            var end = first + length;
            if (options is not CompareOptions.None && !HasSameSounds(text, first, end, words))
            {
                start = first + 1;
                continue;
            }

            var range = origins.Count == 0
                ? new TextRange(first, end)
                : new TextRange(origins[first], origins[end - 1] + 1);
            matches.Add(new PageMatch(content.Block, range, part, drawing));
            start = end;
        }
    }

    // A match can end between a Japanese letter and its mark.
    private static bool HasSameSounds(string text, int start, int end, string words)
    {
        var last = end;
        while (last < text.Length && KanaSounds.IsMark(text[last]))
        {
            last++;
        }

        return KanaSounds.AreEqual(text.AsSpan(start..last), words);
    }

    // The visible parts of the text. If some are hidden, the list contains the place of each
    // remaining character in the whole text.
    private static string FindVisibleText(InlineContent content, List<int> origins)
    {
        if (!content.Items.Exists(IsHidden))
        {
            return content.Text;
        }

        var result = new StringBuilder();
        foreach (var item in content.Items)
        {
            if (IsHidden(item))
            {
                continue;
            }

            for (var i = item.Start; i < item.End; i++)
            {
                result.Append(content.Text[i]);
                origins.Add(i);
            }
        }

        return result.ToString();
    }

    private static bool IsHidden(InlineItem item)
    {
        return item.Kind is InlineItemKind.Text && (!item.Node.IsVisible || item.Node.Style.IsInert);
    }
}
