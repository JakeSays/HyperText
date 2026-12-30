using System.Linq;
using HarfBuzzSharp;
using HyperText.Painting.Fonts;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

public sealed class TextRunFinderTests
{
    [Theory]
    [InlineData("plain text", "plain text")]
    [InlineData("don\u2019t \u2013 \u201Cquote\u201D \u2026 end\u200B.", "don\u2019t \u2013 \u201Cquote\u201D \u2026 end\u200B.")]
    [InlineData("one \u05D0\u05D1 two", "one |\u05D0\u05D1 |two")]
    [InlineData("12 \u05D0\u05D1 34", "12 \u05D0\u05D1 34")]
    [InlineData("a\u2019 \u0430\u0431 b\u2019s", "a\u2019 |\u0430\u0431 |b\u2019s")]
    // Hiragana and Katakana, which fonts treat as one script
    [InlineData("\u3059\u30DA \u6C34", "\u3059\u30DA |\u6C34")]
    // Marks for some scripts: the first one belongs to both Japanese syllabaries, but not to Chinese
    [InlineData("\u90FD\u30FC\u3067", "\u90FD|\u30FC\u3067")]
    [InlineData("\u3001\u90FD\u3002\uD55C", "\u3001\u90FD\u3002|\uD55C")]
    // A mark for some scripts also limits the digit before it
    [InlineData("a1\u064Bb", "a|1\u064B|b")]
    // Both brackets of a pair have the same script
    [InlineData("a (\u0430\u0431) b", "a (|\u0430\u0431|) b")]
    [InlineData("a\uFF08\u6C34\uFF09", "a|\uFF08\u6C34\uFF09")]
    [InlineData("\u6C34\u300C\u3059\u300D\u6C34", "\u6C34\u300C|\u3059\u300D|\u6C34")]
    // Emoji, which can start with a plain digit or sign
    [InlineData("one \U0001F600 two", "one |\U0001F600| two")]
    [InlineData("press 1\uFE0F\u20E3 now", "press |1\uFE0F\u20E3| now")]
    [InlineData("a\u2019 #\uFE0F\u20E3", "a\u2019 |#\uFE0F\u20E3")]
    [InlineData("wow\u203C\uFE0F yes", "wow|\u203C\uFE0F| yes")]
    [InlineData("what\u2049\uFE0F", "what|\u2049\uFE0F")]
    [InlineData("x \U0001F468\u200D\U0001F469\u200D\U0001F467 y", "x |\U0001F468\u200D\U0001F469\u200D\U0001F467| y")]
    [InlineData("(c) \u00A9\uFE0F it", "(c) |\u00A9\uFE0F| it")]
    public void TextIsSplitBetweenScripts(string text, string expected)
    {
        var parts = TextRunFinder.Find(text).Select(run => text[run.Start..run.End]);
        Assert.Equal(expected, string.Join('|', parts));
    }

    [Fact]
    public void RunsKnowTheirScript()
    {
        var runs = TextRunFinder.Find("one \u05D0\u05D1 \U0001F600\u0430");
        Assert.Equal([Script.Latin, Script.Hebrew, Script.Common, Script.Cyrillic], runs.Select(static run => run.Script));
        Assert.Equal([false, false, true, false], runs.Select(static run => run.IsEmoji));
    }

    [Fact]
    public void EmptyTextHasSingleRun()
    {
        var run = Assert.Single(TextRunFinder.Find(""));
        Assert.Equal(0, run.End);
    }
}
