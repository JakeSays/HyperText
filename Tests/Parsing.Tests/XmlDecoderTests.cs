using System;
using System.Text;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class XmlDecoderTests
{
    // Each character of the source stands for one byte.
    [Theory]
    [InlineData("<a>\u00C3\u00A4</a>", null, "<a>\u00E4</a>", "UTF-8")]
    [InlineData("<a>\u00E4</a>", null, "<a>\uFFFD</a>", "UTF-8")]
    [InlineData("<a>\u00E4</a>", "windows-1252", "<a>\u00E4</a>", "windows-1252")]
    [InlineData("<a>\u00C3\u00A4</a>", "unknown", "<a>\u00E4</a>", "UTF-8")]
    [InlineData("<?xml version='1.0' encoding='iso-8859-2'?><a>\u00B1</a>", null, "<?xml version='1.0' encoding='iso-8859-2'?><a>\u0105</a>", "ISO-8859-2")]
    [InlineData("<?xml version='1.0' encoding='iso-8859-2'?><a>\u00E4</a>", "windows-1252", "<?xml version='1.0' encoding='iso-8859-2'?><a>\u00E4</a>", "windows-1252")]
    [InlineData("<?xml version='1.0' encoding='iso-8859-2'?><a>\u00B1</a>", "us-ascii", "<?xml version='1.0' encoding='iso-8859-2'?><a>\u0105</a>", "ISO-8859-2")]
    [InlineData("\u00EF\u00BB\u00BF<a>\u00C3\u00A4</a>", "windows-1252", "<a>\u00E4</a>", "UTF-8")]
    [InlineData("<meta charset='iso-8859-2'/>", null, "<meta charset='iso-8859-2'/>", "UTF-8")]
    [InlineData("", null, "", "UTF-8")]
    public void TheEncodingIsFound(string source, string? charset, string expectedText, string expectedEncoding)
    {
        var result = XmlDecoder.Decode(Encoding.Latin1.GetBytes(source), charset);
        Assert.Equal((expectedText, expectedEncoding), (result.Text, result.EncodingName));
    }

    [Theory]
    [InlineData(false, true, "UTF-16LE")]
    [InlineData(false, false, "UTF-16LE")]
    [InlineData(true, true, "UTF-16BE")]
    [InlineData(true, false, "UTF-16BE")]
    public void WideCharactersAreRecognized(bool isBigEndian, bool hasMark, string expectedEncoding)
    {
        const string Markup = "<?xml version='1.0' encoding='utf-16'?><a>\u00E4</a>";
        var encoding = new UnicodeEncoding(isBigEndian, hasMark);
        ReadOnlySpan<byte> bytes = [.. encoding.GetPreamble(), .. encoding.GetBytes(Markup)];
        var result = XmlDecoder.Decode(bytes, null);
        Assert.Equal((Markup, expectedEncoding), (result.Text, result.EncodingName));
    }
}
