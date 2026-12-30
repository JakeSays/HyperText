using System.Linq;
using HyperText.Layout.Text;
using Xunit;

namespace HyperText.Layout.Tests;

// Words for a double click and for moving the caret from word to word
public sealed class WordRuleTests
{
    [Theory]
    [InlineData("two words", 5, "words")]
    [InlineData("two words", 3, "two")]
    [InlineData("two, words", 3, "two")]
    [InlineData("don't stop", 2, "don't")]
    // Thai words, which do not have spaces between them
    [InlineData("\u0E20\u0E32\u0E29\u0E32\u0E44\u0E17\u0E22", 1, "\u0E20\u0E32\u0E29\u0E32")]
    [InlineData("\u0E20\u0E32\u0E29\u0E32\u0E44\u0E17\u0E22", 5, "\u0E44\u0E17\u0E22")]
    [InlineData("a \u0E20\u0E32\u0E29\u0E32\u0E44\u0E17\u0E22 b", 7, "\u0E44\u0E17\u0E22")]
    // The Japanese sentence "I am a student" and the Chinese one "We like Beijing"
    [InlineData("\u79C1\u306F\u5B66\u751F\u3067\u3059\u3002", 3, "\u5B66\u751F")]
    [InlineData("\u79C1\u306F\u5B66\u751F\u3067\u3059\u3002", 5, "\u3067\u3059")]
    [InlineData("\u79C1\u306F\u5B66\u751F\u3067\u3059\u3002", 6, "\u3067\u3059")]
    [InlineData("\u6211\u4EEC\u559C\u6B22\u5317\u4EAC", 3, "\u559C\u6B22")]
    // A foreign word, in wide and in narrow letters
    [InlineData("\u65B0\u3057\u3044\u30B3\u30F3\u30D4\u30E5\u30FC\u30BF\u30FC", 5, "\u30B3\u30F3\u30D4\u30E5\u30FC\u30BF\u30FC")]
    [InlineData("\u65B0\u3057\u3044\uFF8A\uFF9F\uFF7F\uFF7A\uFF9D", 5, "\uFF8A\uFF9F\uFF7F\uFF7A\uFF9D")]
    public void WordIsAroundPlace(string text, int offset, string expected)
    {
        var word = WordRules.Find(text, offset);
        Assert.Equal(expected, text[word.Start..word.End]);
    }

    [Fact]
    public void WordsFollowEachOther()
    {
        const string Text = "\u0E20\u0E32\u0E29\u0E32\u0E44\u0E17\u0E22\u0E40\u0E1B\u0E47\u0E19";
        Assert.Equal(4, WordRules.FindEnd(Text, 0));
        Assert.Equal(7, WordRules.FindEnd(Text, 4));
        Assert.Equal(11, WordRules.FindEnd(Text, 7));
    }

    // The search for a word only looks at the next characters, and not at the whole sentence.
    [Fact]
    public void LongSentenceIsFast()
    {
        var text = string.Concat(Enumerable.Repeat("\u6211\u4EEC\u559C\u6B22\u5317\u4EAC", 2000));
        var count = 0;
        for (var i = 0; i < text.Length; i = WordRules.FindEnd(text, i))
        {
            count++;
        }

        Assert.Equal(6000, count);
    }
}
