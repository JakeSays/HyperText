using System;
using System.IO;
using System.Linq;
using System.Text;
using HyperText.Editing.Spelling;
using Xunit;

namespace HyperText.Editing.Tests.Spelling;

public sealed class SpellCheckerTests : IDisposable
{
    private const string Rules = "SET UTF-8\nTRY abcdefghijklmnopqrstuvwxyz\nSFX S Y 1\nSFX S 0 s .\n";
    private const string Words = "7\nhello/S\nworld/S\nwell\nknown\ndon't\nparis\nLondon\n";

    // Every test needs its own files.
    private readonly string _folder = Path.Combine(AppContext.BaseDirectory, "spelling-" + Guid.NewGuid().ToString("N"));

    public SpellCheckerTests()
    {
        Directory.CreateDirectory(_folder);
    }

    public void Dispose()
    {
        Directory.Delete(_folder, true);
    }

    [Theory]
    [InlineData("Hello worlds", "")]
    [InlineData("helo world", "helo")]
    [InlineData("London london", "london")]
    [InlineData("HELLO don’t", "")]
    // Only the wrong part of a compound word is marked.
    [InlineData("well-known well-knwon e-world", "knwon")]
    [InlineData("wel\u00ADl", "")]
    // The dictionary cannot know these words.
    [InlineData("привет 世界", "")]
    public void FindsErrors(string text, string expected)
    {
        Assert.Equal(expected, FindErrors(CreateChecker(null), text));
    }

    [Fact]
    public void OneLanguageIsEnough()
    {
        var other = SpellingDictionary.Parse(Encoding.UTF8.GetBytes("SET UTF-8\n"), Encoding.UTF8.GetBytes("2\nпривет\nhallo\n"));
        var checker = new SpellChecker([CreateDictionary(), other], null);
        Assert.Equal("мир", FindErrors(checker, "hello hallo привет мир"));
    }

    // Only the results so far are not in memory anymore.
    [Fact]
    public void LimitDoesNotChangeErrors()
    {
        var checker = new SpellChecker([CreateDictionary()], null, 1);
        Assert.Equal("helo|wrld|helo", FindErrors(checker, "helo hello wrld helo hello"));
    }

    [Fact]
    public void IgnoredWordIsCorrect()
    {
        var checker = CreateChecker(null);
        Assert.Equal("helo", FindErrors(checker, "helo"));
        var version = checker.Version;
        checker.Ignore("helo");
        Assert.NotEqual(version, checker.Version);
        Assert.Equal("Helo", FindErrors(checker, "helo Helo"));
    }

    [Fact]
    public void AddedWordStaysInFile()
    {
        var path = Path.Combine(_folder, "new", "words.txt");
        var checker = CreateChecker(path);
        var other = CreateChecker(path);
        Assert.Equal("htmlctrl", FindErrors(other, "htmlctrl"));
        checker.AddToDictionary("htmlctrl");
        checker.AddToDictionary("htmlctrl");
        Assert.Equal("", FindErrors(checker, "htmlctrl Htmlctrl"));
        Assert.Equal("", FindErrors(other, "htmlctrl"));
        Assert.Equal(["htmlctrl"], File.ReadAllLines(path));
    }

    // An ignored word is only correct in one object, and an added word in all with the same file.
    [Fact]
    public void AcceptedWordsAreReported()
    {
        var path = Path.Combine(_folder, "words.txt");
        var checker = CreateChecker(path);
        var other = CreateChecker(path);
        var reports = new StringBuilder();
        checker.VersionChanged += (_, _) => reports.Append($"1 {FindErrors(checker, "abcd efgh")}, ");
        other.VersionChanged += (_, _) => reports.Append($"2 {FindErrors(other, "abcd efgh")}, ");
        checker.Ignore("abcd");
        checker.Ignore("abcd");
        Assert.Equal("1 efgh, ", reports.ToString());
        other.AddToDictionary("efgh");
        other.AddToDictionary("efgh");
        Assert.Equal("1 efgh, 1 , 2 abcd, ", reports.ToString());
        Assert.True(other.HasPersonalDictionary);
        Assert.False(CreateChecker(null).HasPersonalDictionary);
    }

    [Fact]
    public void SuggestsWords()
    {
        var checker = CreateChecker(null);
        var suggestions = checker.FindSuggestions("wrold", 5, TestContext.Current.CancellationToken);
        Assert.Equal("world", suggestions[0]);
        Assert.True(suggestions.Count <= 5);
        Assert.Empty(checker.FindSuggestions("мир", 5, TestContext.Current.CancellationToken));
    }

    // Many dictionaries are older than Unicode.
    [Theory]
    [InlineData("ISO8859-1", "gr\u00F6\u00DFe", new byte[] { 0x67, 0x72, 0xF6, 0xDF, 0x65 })]
    [InlineData("ISO8859-2", "\u0142aba", new byte[] { 0xB3, 0x61, 0x62, 0x61 })]
    [InlineData("KOI8-R", "\u043C\u0438\u0440", new byte[] { 0xCD, 0xC9, 0xD2 })]
    [InlineData("microsoft-cp1251", "\u043C\u0438\u0440", new byte[] { 0xEC, 0xE8, 0xF0 })]
    public void ReadsOldEncodings(string encoding, string word, byte[] content)
    {
        var rules = Encoding.UTF8.GetBytes($"SET {encoding}\r\nTRY abc\r\n");
        var dictionary = SpellingDictionary.Parse(rules, [.. "1\n"u8, .. content, .. "\n"u8]);
        Assert.True(dictionary.Contains(word));
        Assert.False(dictionary.Contains(word + "x"));
    }

    [Theory]
    [InlineData("xx-YY", "xx-YY")]
    [InlineData("xx_YY", "xx-YY")]
    [InlineData("xx", "xx-XX")]
    [InlineData("xx-ZZ", "xx-XX")]
    [InlineData("yy-ZZ", "yy")]
    [InlineData("en-US", "en-US")]
    [InlineData("qq", null)]
    public void FindsClosestDictionary(string language, string? expected)
    {
        foreach (var name in new[] { "xx_XX", "xx_YY", "xx_XX_variant", "yy", "hyph_qq" })
        {
            File.WriteAllText(Path.Combine(_folder, name + ".aff"), Rules);
            File.WriteAllText(Path.Combine(_folder, name + ".dic"), Words);
        }

        // Both files are necessary.
        File.WriteAllText(Path.Combine(_folder, "qq.aff"), Rules);
        Assert.Equal(expected, DictionarySource.Find(language, [_folder])?.Language);
    }

    [Fact]
    public void BuiltInDictionaryKnowsEnglish()
    {
        var checker = SpellChecker.Create(["en-US"], [], null)!;
        const string Text = "Thank you for your message. I'll be in the office on Wednesday, and we're looking forward to seeing the children's colorful pictures.";
        Assert.Equal("", FindErrors(checker, Text));
        Assert.Equal("recieve|teh", FindErrors(checker, "I recieve teh mail."));
        Assert.Contains("receive", checker.FindSuggestions("recieve", 5, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void MissingLanguageIsNotChecked()
    {
        Assert.Null(SpellChecker.Create(["qq"], [], null));
    }

    private static SpellingDictionary CreateDictionary()
    {
        return SpellingDictionary.Parse(Encoding.UTF8.GetBytes(Rules), Encoding.UTF8.GetBytes(Words));
    }

    private static SpellChecker CreateChecker(string? personalPath)
    {
        var personalWords = personalPath is null
            ? null
            : PersonalDictionary.Open(personalPath);
        return new SpellChecker([CreateDictionary()], personalWords);
    }

    private static string FindErrors(SpellChecker checker, string text)
    {
        return string.Join('|', checker.FindErrors(text).Select(range => text[range.Start..range.End]));
    }
}
