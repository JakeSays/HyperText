using System.Collections.Generic;
using System.Linq;
using System.Text;
using HyperText.Editing.Spelling;
using Xunit;

namespace HyperText.Editing.Tests.Spelling;

public sealed class SuggestionTests
{
    private const int Count = 5;

    // The built-in dictionary is large, so all tests share the checker. Several threads can use it
    // for suggestions.
    private static readonly SpellChecker English = SpellChecker.Create(["en-US"], [], null)!;

    [Theory]
    // A letter is missing, wrong, too much, or in the wrong place.
    [InlineData("Ths", "This")]
    [InlineData("ths", "this")]
    [InlineData("teh", "the")]
    [InlineData("adn", "and")]
    [InlineData("wnat", "want")]
    [InlineData("messge", "message")]
    [InlineData("untill", "until")]
    [InlineData("goign", "going")]
    [InlineData("recieve", "receive")]
    [InlineData("definately", "definitely")]
    [InlineData("tommorow", "tomorrow")]
    // Only an apostrophe, an accent or a capital letter is missing.
    [InlineData("im", "I'm")]
    [InlineData("dont", "don't")]
    [InlineData("youre", "you're")]
    [InlineData("wednesday", "Wednesday")]
    // Two words
    [InlineData("alot", "a lot")]
    [InlineData("thankyou", "thank you")]
    // Capital letters stay.
    [InlineData("Teh", "The")]
    [InlineData("TEH", "THE")]
    [InlineData("Alot", "A lot")]
    public void CommonWordComesFirst(string typo, string expected)
    {
        Assert.Equal(expected, Suggest(English, typo)[0]);
    }

    [Theory]
    [InlineData("wrnig", "wrong")]
    [InlineData("wierd", "weird")]
    [InlineData("gret", "great")]
    public void LikelyWordsAreListed(string typo, string expected)
    {
        Assert.Contains(expected, Suggest(English, typo));
    }

    // The dictionary contains such words, but marks them.
    [Theory]
    [InlineData("shitt")]
    [InlineData("fukc")]
    public void OffensiveWordsAreNotSuggested(string typo)
    {
        Assert.DoesNotContain(Suggest(English, typo), static word => word.StartsWith("shit") || word.StartsWith("fuck"));
    }

    [Fact]
    public void FrequencyDecides()
    {
        const string Words = "2\nform\nfarm\n";
        Assert.Equal(["form", "farm"], Suggest(Create(Words, "form 900\nfarm 10\n"), "frm"));
        Assert.Equal(["farm", "form"], Suggest(Create(Words, "farm 900\nform 10\n"), "frm"));
    }

    // The list of frequencies only contains small letters.
    [Fact]
    public void NamesHaveCapitalLetters()
    {
        const string Words = "3\nnew\nZealand\nZeal\n";
        Assert.Equal("New Zealand", Suggest(Create(Words, "new 900\nzealand 50\nnew zealand 40\n"), "newzealand")[0]);
    }

    // Many dictionaries lack frequencies.
    [Fact]
    public void MistakeDecidesIfFrequenciesAreMissing()
    {
        Assert.Equal("house", Suggest(Create("3\nhouse\nmouse\nhorse\n", null), "huose")[0]);
    }

    [Theory]
    [InlineData("this", "this", 0)]
    [InlineData("ths", "this", 0.96)]
    [InlineData("tihs", "this", 1.25)]
    [InlineData("thiss", "this", 0.55)]
    [InlineData("realy", "really", 0.44)]
    [InlineData("hte", "the", 1.9)]
    [InlineData("cafe", "café", 0.5)]
    [InlineData("", "a", 1.61)]
    public void MistakesHaveCosts(string typed, string word, double expected)
    {
        Assert.Equal(expected, new MistakeMeter(new MistakeCosts()).Measure(typed, word, 10), 0.001);
    }

    [Fact]
    public void LimitEndsMeasurement()
    {
        Assert.Equal(MistakeMeter.Impossible, new MistakeMeter(new MistakeCosts()).Measure("abc", "xyz", 5));
    }

    private static List<string> Suggest(SpellChecker checker, string typo)
    {
        Assert.Equal(typo, string.Concat(checker.FindErrors(typo).Select(range => typo[range.Start..range.End])));
        return checker.FindSuggestions(typo, Count, TestContext.Current.CancellationToken);
    }

    private static SpellChecker Create(string words, string? frequencies)
    {
        var usedFrequencies = frequencies is null
            ? null
            : WordFrequencies.Parse(frequencies);
        var dictionary = SpellingDictionary.Parse(Encoding.UTF8.GetBytes("SET UTF-8\n"), Encoding.UTF8.GetBytes(words), usedFrequencies);
        return new SpellChecker([dictionary], null);
    }
}
