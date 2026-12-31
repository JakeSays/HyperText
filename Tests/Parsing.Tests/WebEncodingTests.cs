using System;
using System.Text;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class WebEncodingTests
{
    // Every character that an encoding can write has to come back the same, except for the few that
    // the standard replaces.
    [Theory]
    [InlineData("windows-1252", 0)]
    [InlineData("windows-1251", 0)]
    [InlineData("koi8-r", 0)]
    [InlineData("iso-8859-8-i", 0)]
    [InlineData("x-user-defined", 0)]
    [InlineData("shift_jis", 3)]
    [InlineData("euc-jp", 3)]
    [InlineData("iso-2022-jp", 64)]
    [InlineData("euc-kr", 0)]
    [InlineData("big5", 0)]
    [InlineData("gbk", 18)]
    [InlineData("gb18030", 18)]
    public void CharactersComeBack(string label, int replacedCount)
    {
        var encoding = (Encoding)WebEncoding.Find(label)!.Clone();
        encoding.EncoderFallback = new EncoderReplacementFallback("");
        var count = 0;
        for (var i = 0; i <= 0x10FFFF; i++)
        {
            if (!Rune.TryCreate(i, out var character))
            {
                continue;
            }

            var bytes = encoding.GetBytes(character.ToString());
            if (bytes.Length > 0 && encoding.GetString(bytes) != character.ToString())
            {
                count++;
            }
        }

        Assert.Equal(replacedCount, count);
    }

    [Theory]
    [InlineData("windows-1252", "\u20ACa\u00E9", "80 61 E9")]
    [InlineData("shift_jis", "\u3042\uFF71\u00A5\u2212", "82 A0 B1 5C 81 7C")]
    [InlineData("euc-jp", "\u3042\uFF71\u203E", "A4 A2 8E B1 7E")]
    [InlineData("iso-2022-jp", "a\u3042b", "61 1B 24 42 24 22 1B 28 42 62")]
    [InlineData("iso-2022-jp", "\u00A5\uFF71", "1B 28 4A 5C 1B 24 42 25 22 1B 28 42")]
    [InlineData("euc-kr", "\uAC00", "B0 A1")]
    [InlineData("big5", "\u5341\u4E00", "A4 51 A4 40")]
    [InlineData("gbk", "\u20AC\u4E00", "80 D2 BB")]
    [InlineData("gb18030", "\u20AC\uE81E\uD83D\uDE00", "A2 E3 FE 59 94 39 FC 36")]
    [InlineData("x-user-defined", "\uF7FF", "FF")]
    public void KnownTextHasKnownBytes(string label, string text, string expected)
    {
        var bytes = WebEncoding.Find(label)!.GetBytes(text);
        Assert.Equal(expected.Replace(" ", "", StringComparison.Ordinal), Convert.ToHexString(bytes));
    }

    [Fact]
    public void AMissingCharacterBecomesTheReplacement()
    {
        Assert.Equal("a?b"u8.ToArray(), WebEncoding.Find("windows-1252")!.GetBytes("a\u3042b"));
    }

    // The parts can end inside of a character, and the state of the encoding stays from one part to
    // the next.
    [Fact]
    public void ATextCanArriveInParts()
    {
        var encoder = WebEncoding.Find("gb18030")!.GetEncoder();
        var output = new byte[8];
        Assert.Equal(0, encoder.GetByteCount(['\uD83D'], 0, 1, false));
        Assert.Equal(0, encoder.GetBytes(['\uD83D'], output, false));
        Assert.Equal(4, encoder.GetByteCount(['\uDE00'], 0, 1, true));
        Assert.Equal(4, encoder.GetBytes(['\uDE00'], output, true));
        Assert.Equal("9439FC36", Convert.ToHexString(output, 0, 4));

        encoder = WebEncoding.Find("iso-2022-jp")!.GetEncoder();
        Assert.Equal(5, encoder.GetBytes(['\u3042'], output, false));
        Assert.Equal(2, encoder.GetBytes(['\u3042'], output, false));
        Assert.Equal(3, encoder.GetBytes([], output, true));
        Assert.Equal("1B2842", Convert.ToHexString(output, 0, 3));
        encoder.GetBytes(['\u3042'], output, false);
        encoder.Reset();
        Assert.Equal(1, encoder.GetBytes(['a'], output, true));
    }

    [Theory]
    [InlineData("utf-8", "utf-8")]
    [InlineData("utf-16", "utf-16")]
    [InlineData("latin1", "windows-1252")]
    public void ALabelHasItsEncoding(string label, string name)
    {
        Assert.Equal(name, WebEncoding.Find(label)!.WebName);
    }

    [Fact]
    public void AnUnknownLabelDoesNotHaveOne()
    {
        Assert.Null(WebEncoding.Find("klingon"));
    }

    [Fact]
    public void UrisOfOldPagesUseTheirEncoding()
    {
        var result = HtmlDecoder.Decode("<meta charset=windows-1251><a href='http://a.example/\u00E4?\u00E4&\u20AC'>"u8, "windows-1251");
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(result.Text, TestContext.Current.CancellationToken).Document;
        document.Encoding = result.Encoding;
        document.Body!.SetAttribute("title", "");
        var link = (AnchorElement)document.Body.FirstElementChild!;
        link.Href = "http://a.example/\u0434?\u0434&\u00E9";
        Assert.Equal("http://a.example/%D0%B4?%E4&%26%23233%3B", link.Href);
    }
}
