using System.Collections.Generic;
using HyperText.Layout.Text;
using Xunit;

namespace HyperText.Layout.Tests;

// The places where a line can end. All results are those of Chrome.
public sealed class LineBreakFinderTests
{
    [Theory]
    [InlineData("two words", "two |words")]
    [InlineData("e-mail and/or", "e-|mail |and/or")]
    [InlineData("\u65E5\u672C\u8A9E\u3002", "\u65E5|\u672C|\u8A9E\u3002")]
    // Thai, Lao, Khmer and Burmese do not have spaces between words, so a dictionary finds them
    [InlineData("\u0E20\u0E32\u0E29\u0E32\u0E44\u0E17\u0E22\u0E40\u0E1B\u0E47\u0E19\u0E20\u0E32\u0E29\u0E32", "\u0E20\u0E32\u0E29\u0E32|\u0E44\u0E17\u0E22|\u0E40\u0E1B\u0E47\u0E19|\u0E20\u0E32\u0E29\u0E32")]
    [InlineData("\u0E9E\u0EB2\u0EAA\u0EB2\u0EA5\u0EB2\u0EA7\u0EC0\u0E9B\u0EB1\u0E99\u0E9E\u0EB2\u0EAA\u0EB2", "\u0E9E\u0EB2\u0EAA\u0EB2|\u0EA5\u0EB2\u0EA7|\u0EC0\u0E9B\u0EB1\u0E99|\u0E9E\u0EB2\u0EAA\u0EB2")]
    [InlineData("\u1797\u17B6\u179F\u17B6\u1781\u17D2\u1798\u17C2\u179A\u1787\u17B6\u1797\u17B6\u179F\u17B6", "\u1797\u17B6\u179F\u17B6\u1781\u17D2\u1798\u17C2\u179A|\u1787\u17B6|\u1797\u17B6\u179F\u17B6")]
    [InlineData("\u1000\u103B\u103D\u1014\u103A\u1010\u1031\u102C\u103A\u1005\u102C\u1021\u102F\u1015\u103A\u1016\u1010\u103A\u101E\u100A\u103A", "\u1000\u103B\u103D\u1014\u103A\u1010\u1031\u102C\u103A|\u1005\u102C\u1021\u102F\u1015\u103A|\u1016\u1010\u103A\u101E\u100A\u103A")]
    // Other text around such words
    [InlineData("a \u0E20\u0E32\u0E29\u0E32\u0E44\u0E17\u0E22 b", "a |\u0E20\u0E32\u0E29\u0E32|\u0E44\u0E17\u0E22 |b")]
    [InlineData("(\u0E20\u0E32\u0E29\u0E32\u0E44\u0E17\u0E22)", "(\u0E20\u0E32\u0E29\u0E32|\u0E44\u0E17\u0E22)")]
    // The sign for a repetition belongs to the word before it
    [InlineData("\u0E15\u0E48\u0E32\u0E07\u0E46\u0E20\u0E32\u0E29\u0E32", "\u0E15\u0E48\u0E32\u0E07\u0E46|\u0E20\u0E32\u0E29\u0E32")]
    public void LinesEndBetweenWords(string text, string expected)
    {
        Assert.Equal(expected, FindParts(text, "", WordBreakMode.Normal));
    }

    [Theory]
    [InlineData("ja", "\u4ECA\u65E5\u306F\u5929\u6C17\u3067\u3059\u3002", "\u4ECA\u65E5\u306F|\u5929\u6C17\u3067\u3059\u3002")]
    [InlineData("ja-JP", "\u79C1\u306E\u540D\u524D\u3067\u3059", "\u79C1\u306E|\u540D\u524D\u3067\u3059")]
    // In all other languages, the usual rules apply
    [InlineData("zh", "\u4ECA\u65E5\u306F", "\u4ECA|\u65E5|\u306F")]
    [InlineData("", "\u4ECA\u65E5\u306F", "\u4ECA|\u65E5|\u306F")]
    public void LinesEndBetweenPhrases(string language, string text, string expected)
    {
        Assert.Equal(expected, FindParts(text, language, WordBreakMode.Phrase));
    }

    // For "white-space: break-spaces". The space with the width of a digit keeps the characters
    // beside it together.
    [Theory]
    [InlineData("a  b", "a | |b")]
    [InlineData("\u3042\u3000\u3000\u3042", "\u3042\u3000|\u3000|\u3042")]
    [InlineData("\u3042\u2007\u3042\u3042", "\u3042\u2007\u3042|\u3042")]
    [InlineData("\u3042\u00A0\u3042", "\u3042\u00A0\u3042")]
    public void LinesEndAfterEverySpace(string text, string expected)
    {
        Assert.Equal(expected, FindParts(text, "", WordBreakMode.Normal, true));
    }

    // The search can start anywhere, and in both directions.
    [Fact]
    public void PlacesDoNotDependOnOrder()
    {
        const string Text = "a \u0E20\u0E32\u0E29\u0E32\u0E44\u0E17\u0E22\u0E40\u0E1B\u0E47\u0E19\u0E20\u0E32\u0E29\u0E32 b\u0E20\u0E32\u0E29\u0E32\u0E44\u0E17\u0E22";
        var forward = new List<bool>();
        var finder = new LineBreakFinder(Text);
        for (var i = 1; i < Text.Length; i++)
        {
            forward.Add(finder.IsBreakable(i));
        }

        var backward = new List<bool>();
        for (var i = Text.Length - 1; i >= 1; i--)
        {
            backward.Add(finder.IsBreakable(i));
        }

        backward.Reverse();
        Assert.Equal(forward, backward);
    }

    private static string FindParts(string text, string language, WordBreakMode mode, bool breaksAfterEverySpace = false)
    {
        var finder = new LineBreakFinder(text)
        {
            Mode = mode,
            BreaksAfterEverySpace = breaksAfterEverySpace,
        };
        finder.SetLanguage(language, LineBreakStrictness.Default);
        var parts = new List<string>();
        var start = 0;
        while (start < text.Length)
        {
            var end = finder.FindNext(start + 1);
            parts.Add(text[start..end]);
            start = end;
        }

        return string.Join('|', parts);
    }
}
