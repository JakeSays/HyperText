using System.Linq;
using HarfBuzzSharp;
using Std.Html.Painting.Fonts;
using Xunit;

namespace Std.Html.Painting.Tests.Fonts;

public sealed class TextRunFinderTests
{
    [Theory]
    [InlineData("plain text", "plain text")]
    [InlineData("don\u2019t \u2013 \u201Cquote\u201D \u2026 end\u200B.", "don\u2019t \u2013 \u201Cquote\u201D \u2026 end\u200B.")]
    [InlineData("one \u05D0\u05D1 two", "one |\u05D0\u05D1 |two")]
    [InlineData("12 \u05D0\u05D1 34", "12 \u05D0\u05D1 34")]
    [InlineData("a\u2019 \u0430\u0431 b\u2019s", "a\u2019 |\u0430\u0431 |b\u2019s")]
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
