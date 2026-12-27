using System;
using System.Collections.Generic;
using System.Globalization;
using Std.Html.Css;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Inline;

namespace Std.Html.Layout.Positions;

// Searches the visible text of a page. A match can go through several elements, but never from one block to the next.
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
        var words = searchedText.Replace(NoBreakSpace, ' ');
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
            if (text.Parts[i].Content is { } content && knownBlocks.Add(content.Block))
            {
                AddMatches(matches, content, i, words, options, culture.CompareInfo);
            }
        }

        return matches;
    }

    private static void AddMatches(List<PageMatch> matches, InlineContent content, int part, string words, CompareOptions options, CompareInfo rules)
    {
        if (content.Block.Style.Text.Visibility is not CssValueKeyword.Visible)
        {
            return;
        }

        var text = content.Text.Replace(NoBreakSpace, ' ');
        var start = 0;
        while (start < text.Length)
        {
            var index = rules.IndexOf(text.AsSpan(start), words, options, out var length);
            if (index < 0 || length == 0)
            {
                return;
            }

            var range = new TextRange(start + index, start + index + length);
            matches.Add(new PageMatch(content.Block, range, part));
            start = range.End;
        }
    }
}
