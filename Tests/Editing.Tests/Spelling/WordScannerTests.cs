using System.Linq;
using HyperText.Editing.Spelling;
using Xunit;

namespace HyperText.Editing.Tests.Spelling;

public sealed class WordScannerTests
{
    private const char Separator = '|';

    [Theory]
    [InlineData("One two, three.", "One|two|three")]
    [InlineData("(one) \"two\" 'three' “four”", "one|two|three|four")]
    [InlineData("don't, the dogs' o’clock", "don't|the|dogs|o’clock")]
    [InlineData("well-known -- and/or a – b", "well-known|and|or")]
    [InlineData("end.Start of it", "end|Start|of|it")]
    [InlineData("naïve cafe\u0301 Größe", "naïve|cafe\u0301|Größe")]
    [InlineData("привет мир", "привет|мир")]
    [InlineData("a\uFFFCbc\nde", "bc|de")]
    public void FindsWords(string text, string expected)
    {
        Assert.Equal(expected, Find(text));
    }

    [Theory]
    [InlineData("https://a.example/some/path?x=y")]
    [InlineData("<https://a.example/>")]
    [InlineData("www.Example.COM")]
    [InlineData("example.com, notes.txt")]
    [InlineData("example.com/Path")]
    [InlineData("some.body@a.example")]
    [InlineData("mailto:somebody")]
    [InlineData("/usr/share/words ~/words C:\\Words")]
    [InlineData("#topic @somebody")]
    [InlineData("abc123 3rd some_name")]
    [InlineData("e.g. U.S.A. Ph.D. x")]
    public void LeavesOutOtherText(string text)
    {
        Assert.Equal("", Find(text));
    }

    private static string Find(string text)
    {
        return string.Join(Separator, WordScanner.FindWords(text).Select(range => text[range.Start..range.End]));
    }
}
