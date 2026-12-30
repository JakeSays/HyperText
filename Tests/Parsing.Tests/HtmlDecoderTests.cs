using System.Linq;
using System.Text;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class HtmlDecoderTests
{
    // Long enough to get past the part of a message that is always searched.
    private const int LongLength = 1_100;

    [Theory]
    [InlineData("\u00EF\u00BB\u00BF<meta charset=koi8-r>\u00C3\u00A9", "windows-1251", "UTF-8", "<meta charset=koi8-r>\u00E9")]
    [InlineData("\u00FE\u00FF\0a", "utf-8", "UTF-16BE", "a")]
    [InlineData("\u00FF\u00FEa\0", null, "UTF-16LE", "a")]
    [InlineData("\u00EF\u00BB", "windows-1252", "windows-1252", "\u00EF\u00BB")]
    public void AByteOrderMarkOverridesEverything(string bytes, string? charset, string encodingName, string text)
    {
        CheckResult(bytes, charset, encodingName, text);
    }

    [Theory]
    [InlineData("<meta charset=utf-8>\u00E9", "iso-8859-1", "windows-1252")]
    [InlineData("<meta charset=utf-8>\u00E9", " ISO-8859-1 ", "windows-1252")]
    [InlineData("<meta charset=utf-8>\u00E9", "Windows-1251", "windows-1251")]
    [InlineData("<meta charset=utf-8>x", "us-ascii", "windows-1252")]
    [InlineData("a\0", "utf-16", "UTF-16LE")]
    [InlineData("\u00C3\u00A9", "iso-8859-1", "windows-1252")]
    public void TheCharsetOfThePartOverridesTheMarkup(string bytes, string charset, string encodingName)
    {
        Assert.Equal(encodingName, Decode(bytes, charset).EncodingName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("unknown-8bit")]
    [InlineData("utf-7")]
    [InlineData("utf-32")]
    public void AnUnknownCharsetIsIgnored(string? charset)
    {
        Assert.Equal("KOI8-R", Decode("<meta charset=koi8-r>\u00E9", charset).EncodingName);
    }

    // The bytes prove that the label is wrong.
    [Theory]
    [InlineData("<meta charset=koi8-r>\u00E9", "KOI8-R")]
    [InlineData("\u00C3\u00A9", "UTF-8")]
    [InlineData("\u00E9", "windows-1252")]
    public void AFalseAsciiLabelIsIgnored(string bytes, string encodingName)
    {
        Assert.Equal(encodingName, Decode(bytes, "US-ASCII").EncodingName);
        Assert.Equal(encodingName, Decode(bytes, "ascii").EncodingName);
        Assert.Equal(encodingName, Decode(bytes, "ANSI_X3.4-1968").EncodingName);
    }

    [Theory]
    [InlineData("", "UTF-8", "")]
    [InlineData("abc", "UTF-8", "abc")]
    [InlineData("caf\u00C3\u00A9", "UTF-8", "caf\u00E9")]
    [InlineData("caf\u00E9 \u0093x\u0094", "windows-1252", "caf\u00E9 \u201Cx\u201D")]
    public void WithoutADeclarationValidUtf8IsRecognized(string bytes, string encodingName, string text)
    {
        CheckResult(bytes, null, encodingName, text);
    }

    // The cases of the Web Platform Tests for the charset of a page, and a few more.
    [Theory]
    [InlineData("<!DOCTYPE html><head><meta charset=\"windows-1251\"></head>", true)]
    [InlineData("<meta charset='windows-1251'/>", true)]
    [InlineData("<META CHARSET = Windows-1251 >", true)]
    [InlineData("<meta http-equiv=\"Content-Type\" content=\"text/html; charset=windows-1251\">", true)]
    [InlineData("<meta content=\"text/html;charset=windows-1251\" http-equiv=\"content-type\"/>", true)]
    [InlineData("<meta http-equiv=Content-Type content='text/html; charset = \"windows-1251\"; x'>", true)]
    [InlineData("<meta http-equiv=Content-Type content='charset charset=windows-1251;'>", true)]
    [InlineData("<meta http-equiv=Content-Type content='text/html; charset=\"windows-1251'>", false)]
    [InlineData("<meta http-equiv=refresh content='text/html; charset=windows-1251'>", false)]
    [InlineData("<meta content='text/html; charset=windows-1251'>", false)]
    [InlineData("<meta charset=nonsense><meta charset=windows-1251>", true)]
    [InlineData("<head><bogus><meta charset=windows-1251></head>", true)]
    [InlineData("<object><meta charset=windows-1251></object>", true)]
    [InlineData("<svg><meta charset=windows-1251></svg>", true)]
    [InlineData("<svg><![CDATA[<meta charset=windows-1251>]]></svg>", false)]
    [InlineData("<template><meta charset=windows-1251></template>", true)]
    [InlineData("<body><p>text<meta charset=windows-1251>", true)]
    [InlineData("<!--<meta charset=windows-1251>-->", false)]
    [InlineData("<script><meta charset=windows-1251></script>", false)]
    [InlineData("<style><meta charset=windows-1251></style>", false)]
    [InlineData("<title><meta charset=windows-1251></title>", false)]
    [InlineData("<title>\u00E6</title><meta charset=windows-1251>", true)]
    [InlineData("<meta charset=windows-1251", false)]
    public void TheMetaTagDeclaresTheEncoding(string head, bool isDeclared)
    {
        var expected = isDeclared
            ? "windows-1251"
            : "windows-1252";
        Assert.Equal(expected, Decode($"{head}\u00E6", null).EncodingName);
    }

    // The search goes on for as long as the head lasts.
    [Theory]
    [InlineData("<head><!--", "--><meta charset=windows-1251>", true)]
    [InlineData("<head><style>", "</style><meta charset=windows-1251>", true)]
    [InlineData("<head></head><!--", "--><meta charset=windows-1251>", false)]
    [InlineData("<bogus><!--", "--><meta charset=windows-1251>", false)]
    [InlineData("<template><!--", "--></template><meta charset=windows-1251>", false)]
    [InlineData("<noscript><template></template><!--", "--><meta charset=windows-1251></noscript>", false)]
    public void ALateMetaTagOnlyCountsInTheHead(string start, string end, bool isDeclared)
    {
        var expected = isDeclared
            ? "windows-1251"
            : "windows-1252";
        var filler = new string('x', LongLength);
        Assert.Equal(expected, Decode($"{start}{filler}{end}\u00E6", null).EncodingName);
    }

    [Theory]
    [InlineData("<?xml version=\"1.0\" encoding=\"windows-1251\"?>", "windows-1251")]
    [InlineData("<?xml encoding = 'windows-1251'>", "windows-1251")]
    [InlineData("<?xml encoding='utf-16'?>", "UTF-8")]
    [InlineData("<?xml encoding='windows-1251'?><meta charset=koi8-r>", "KOI8-R")]
    [InlineData("<?xml encoding=' windows-1251'?>", "windows-1252")]
    [InlineData("<?xml encoding=windows-1251?>", "windows-1252")]
    [InlineData("<?xml encoding='windows-1251?>", "windows-1252")]
    [InlineData("<?xml version='1.0'?>", "windows-1252")]
    [InlineData("<?xml encoding='windows-1251'", "windows-1252")]
    [InlineData(" <?xml encoding='windows-1251'?>", "windows-1252")]
    public void AnXmlDeclarationCountsAtTheStart(string start, string encodingName)
    {
        Assert.Equal(encodingName, Decode($"{start}\u00E6", null).EncodingName);
    }

    [Fact]
    public void AnXmlDeclarationInUtf16IsRecognized()
    {
        const string Markup = "<?xml version='1.0'?><p>\u20AC";
        var littleEndian = HtmlDecoder.Decode(Encoding.Unicode.GetBytes(Markup), null);
        Assert.Equal("UTF-16LE", littleEndian.EncodingName);
        Assert.Equal(Markup, littleEndian.Text);
        var bigEndian = HtmlDecoder.Decode(Encoding.BigEndianUnicode.GetBytes(Markup), null);
        Assert.Equal("UTF-16BE", bigEndian.EncodingName);
        Assert.Equal(Markup, bigEndian.Text);
    }

    [Theory]
    [InlineData("<meta charset=utf-16>\u00C3\u00A9", "UTF-8")]
    [InlineData("<meta charset=utf-16be>\u00C3\u00A9", "UTF-8")]
    [InlineData("<meta charset=x-user-defined>\u00E9", "windows-1252")]
    public void ADeclarationThatCannotBeTrueIsCorrected(string bytes, string encodingName)
    {
        Assert.Equal(encodingName, Decode(bytes, null).EncodingName);
    }

    // The search tokenizes the markup, so its time has to grow in proportion to the length.
    [Fact]
    public void LargeInputsAreDecoded()
    {
        const int LargeCount = 1_000_000;
        var markup = string.Concat(Enumerable.Repeat("<style>", LargeCount)) + "\u00E9";
        Assert.Equal("windows-1252", Decode(markup, null).EncodingName);
        var unclosed = "<meta content='" + string.Concat(Enumerable.Repeat("charset ", LargeCount)) + "' http-equiv=content-type>\u00E9";
        Assert.Equal("windows-1252", Decode(unclosed, null).EncodingName);
    }

    private static void CheckResult(string bytes, string? charset, string encodingName, string text)
    {
        var result = Decode(bytes, charset);
        Assert.Equal(encodingName, result.EncodingName);
        Assert.Equal(text, result.Text);
    }

    // Each character of the text stands for one byte.
    private static HtmlDecodeResult Decode(string bytes, string? charset)
    {
        return HtmlDecoder.Decode(Encoding.Latin1.GetBytes(bytes), charset);
    }
}
