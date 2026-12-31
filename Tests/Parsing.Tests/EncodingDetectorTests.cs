using System;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class EncodingDetectorTests
{
    private const string Russian = "\u00D1\u00FA\u00E5\u00F8\u00FC \u00E6\u00E5 \u00E5\u00F9\u00B8 \u00FD\u00F2\u00E8\u00F5 \u00EC\u00FF\u00E3\u00EA\u00E8\u00F5 \u00E1\u00F3\u00EB\u00EE\u00EA";
    private const string Japanese = "\u001B$B$3$s$K$A$O\u001B(B";

    public static TheoryData<int, string> SampleNumbers
    {
        get
        {
            var data = new TheoryData<int, string>();
            foreach (var (index, line) in ReadSamples().Index())
            {
                data.Add(index, line.Split(' ')[0]);
            }

            return data;
        }
    }

    // The samples are from the unit tests of Chromium's detector.
    [Theory]
    [MemberData(nameof(SampleNumbers))]
    public void ASampleHasTheExpectedEncoding(int number, string expected)
    {
        var bytes = Convert.FromHexString(ReadSamples()[number].Split(' ')[1]);
        var candidate = EncodingDetector.DetectCandidate(bytes, null).Candidate;
        Assert.Equal(expected, candidate.ToString());
    }

    [Fact]
    public void ALongJapaneseTextIsReliable()
    {
        var bytes = Convert.FromHexString(ReadSamples()[^1].Split(' ')[1]);
        Assert.True(EncodingDetector.DetectCandidate(bytes, null).IsReliable);
    }

    [Fact]
    public void AnEmptyTextHasAResult()
    {
        Assert.Equal(CharacterEncoding.Windows1252, EncodingDetector.Detect([], null));
    }

    // From the unit tests as well. In browsers, damaged text that was converted to UTF-8 twice
    // counts as UTF-8.
    [Theory]
    [InlineData("C3A2E2809AC2AC")]
    [InlineData("C382C281")]
    [InlineData("C386E28099")]
    [InlineData("C3A2E282ACE284A2")]
    [InlineData("C38BC593")]
    [InlineData("C383C692")]
    [InlineData("C383CB86")]
    [InlineData("C383C2BF")]
    [InlineData("C385C28F3AC38CC2953AC385C28F3AC38AC2BE3AC385C28F3AC385C2AD3AC38AC2BB3AC385C28F3AC3A7C292C2B0")]
    [InlineData("2020C3A7C292C2B0C3A5C2A2C283C3A3C283C2BBC3A5C285C2ACC3A5C2AEC2B3C3A3C280C280C3A4C2BAC28BC3A5C285C2B8")]
    public void DoubleUtf8IsUtf8(string bytes)
    {
        Assert.Equal(CharacterEncoding.Utf8, EncodingDetector.Detect(Convert.FromHexString(bytes), null));
    }

    // One letter is not enough for the statistics, so everything depends on the origin. The last
    // two cases are the most frequent Korean name, which is something else in Japanese.
    [Theory]
    [InlineData("\u00E9", null, null, null, "windows-1252")]
    [InlineData("\u00E9", "example.pl", null, null, "ISO-8859-2")]
    [InlineData("\u00E9", "EXAMPLE.PL", null, null, "ISO-8859-2")]
    [InlineData("\u00E9", "example.pl.international", null, null, "windows-1252")]
    [InlineData("\u00E9", null, "ru", null, "windows-1251")]
    [InlineData("\u00E9", null, "ru-RU", null, "windows-1251")]
    [InlineData("\u00E9", null, "xx", null, "windows-1252")]
    [InlineData("\u00E9", null, null, "windows-1250", "windows-1250")]
    [InlineData("\u00E9", null, null, "unknown", "windows-1252")]
    [InlineData("\u00B1\u00E8", null, null, null, "EUC-KR")]
    [InlineData("\u00B1\u00E8", "example.jp", null, null, "EUC-JP")]
    public void HintsDecideAboutAShortText(string text, string? domain, string? language, string? outerEncoding, string expected)
    {
        var hints = new EncodingHints(domain, language, outerEncoding);
        var result = HtmlDecoder.Decode(Encoding.Latin1.GetBytes(text), null, hints);
        Assert.Equal(expected, result.EncodingName);
    }

    // The bytes are the start of an image, so the detector does not find any encoding.
    [Theory]
    [InlineData(null, null, null, "windows-1252")]
    [InlineData("example.co.jp", "ru", null, "Shift_JIS")]
    [InlineData("example.LT", null, null, "windows-1257")]
    [InlineData("example.eg", null, null, "windows-1256")]
    [InlineData("example.de", "ru", null, "windows-1252")]
    [InlineData("example.com", "ru-RU", null, "windows-1251")]
    [InlineData(null, "zh-Hans", null, "GBK")]
    [InlineData(null, "zh-Hant-HK", null, "Big5")]
    [InlineData(null, "en", null, "windows-1252")]
    [InlineData("example.jp", "ru", "koi8-r", "KOI8-R")]
    [InlineData("example.jp", null, "utf-8", "Shift_JIS")]
    [InlineData("example.jp", null, "utf-16", "Shift_JIS")]
    public void TheOriginDecidesIfTheDetectorFails(string? domain, string? language, string? outerEncoding, string expected)
    {
        var hints = new EncodingHints(domain, language, outerEncoding);
        var result = HtmlDecoder.Decode([0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A], null, hints);
        Assert.Equal(expected, result.EncodingName);
    }

    // The table lacks these tags, so each of them has to lead to a language that is in the table.
    [Theory]
    [InlineData("zh-Hant", "zh-TW")]
    [InlineData("zh-HK", "zh-TW")]
    [InlineData("zh-Hans-CN", "zh")]
    [InlineData("DE-at", "de")]
    public void ARegionHasTheHintsOfItsLanguage(string tag, string language)
    {
        var scores = EncodingHintTable.Instance.FindLanguage(tag);
        Assert.NotNull(scores);
        Assert.Same(EncodingHintTable.Instance.FindLanguage(language), scores);
    }

    [Theory]
    [InlineData("", "windows-1251")]
    [InlineData("<title>Hello</title><p class=x>", "windows-1251")]
    public void AMessageWithoutADeclarationIsReadable(string markup, string expected)
    {
        var result = HtmlDecoder.Decode(Encoding.Latin1.GetBytes($"{markup}{Russian}"), null);
        Assert.Equal(expected, result.EncodingName);
        Assert.EndsWith("\u0431\u0443\u043B\u043E\u043A", result.Text, StringComparison.Ordinal);
    }

    // The text is valid ASCII, so nothing except the escape sequences shows the encoding.
    [Theory]
    [InlineData(null)]
    [InlineData("us-ascii")]
    public void JapaneseMailIsRecognized(string? charset)
    {
        var result = HtmlDecoder.Decode(Encoding.Latin1.GetBytes($"<p>{Japanese}</p>"), charset);
        Assert.Equal("ISO-2022-JP", result.EncodingName);
        Assert.Equal("<p>\u3053\u3093\u306B\u3061\u306F</p>", result.Text);
    }

    [Fact]
    public void ASingleEscapeCharacterChangesNothing()
    {
        Assert.Equal("UTF-8", HtmlDecoder.Decode("a\u001B[0mb"u8, null).EncodingName);
    }

    // Encodings that also exist as candidates must have the same identifier, or a hint would do
    // nothing.
    [Fact]
    public void AlmostEveryEncodingIsACandidate()
    {
        var missing = Enum.GetValues<CharacterEncoding>().Where(encoding => EncodingCandidateInfo.Find(encoding) is null);
        CharacterEncoding[] expected =
        [
            CharacterEncoding.Iso88598I,
            CharacterEncoding.Iso885914,
            CharacterEncoding.Iso885916,
            CharacterEncoding.Windows1258,
            CharacterEncoding.XMacCyrillic,
            CharacterEncoding.Replacement,
            CharacterEncoding.XUserDefined,
        ];
        Assert.Equal(expected, missing);
    }

    [Fact]
    public void TheInformationIsInTheOrderOfTheCandidates()
    {
        foreach (var candidate in Enum.GetValues<EncodingCandidate>())
        {
            Assert.Equal(candidate, EncodingCandidateInfo.GetInfo(candidate).Candidate);
        }

        Assert.Equal(Enum.GetValues<EncodingCandidate>().Length, EncodingCandidateInfo.Count);
    }

    private static string[] ReadSamples()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "TestData", "EncodingSamples.txt");
        return [.. File.ReadLines(path).Where(line => line is not ['#', ..])];
    }
}
