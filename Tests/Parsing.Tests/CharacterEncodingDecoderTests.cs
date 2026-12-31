using System;
using System.Linq;
using System.Text;
using Xunit;

namespace HyperText.Parsing.Tests;

// The cases with hexadecimal bytes are from the Web Platform Tests, except where a comment says
// otherwise.
public sealed class CharacterEncodingDecoderTests
{
    private const int RandomCount = 2_000;
    private const int MaximumRandomLength = 40;

    [Fact]
    public void EveryEncodingHasANameThatIsALabel()
    {
        foreach (var encoding in Enum.GetValues<CharacterEncoding>())
        {
            var name = EncodingLabels.GetName(encoding);
            Assert.Equal(encoding, EncodingRegistry.FindEncoding(name));
            Assert.Equal(encoding, EncodingRegistry.FindEncoding($"\t{name.ToUpperInvariant()}\n"));
            Assert.Null(EncodingRegistry.FindEncoding($"{name}x"));
        }
    }

    [Theory]
    [InlineData("latin1", "windows-1252")]
    [InlineData("iso-8859-9", "windows-1254")]
    [InlineData("gb2312", "GBK")]
    [InlineData("ks_c_5601-1987", "EUC-KR")]
    [InlineData("windows-31j", "Shift_JIS")]
    [InlineData("iso-2022-kr", "replacement")]
    [InlineData("tis-620", "windows-874")]
    [InlineData("utf-16", "UTF-16LE")]
    public void LabelsHaveTheMeaningThatBrowsersGiveThem(string label, string expectedName)
    {
        Assert.Equal(expectedName, EncodingLabels.GetName(GetEncoding(label)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("utf-7")]
    [InlineData("utf-32")]
    [InlineData("utf\u00A08")]
    [InlineData("\u00A0utf-8")]
    [InlineData("\u212Aoi8-r")]
    public void OtherLabelsAreUnknown(string label)
    {
        Assert.Null(EncodingRegistry.FindEncoding(label));
    }

    [Fact]
    public void ALongLabelIsUnknown()
    {
        Assert.Null(EncodingRegistry.FindEncoding(new string('x', 1_000_000)));
    }

    [Theory]
    [InlineData("windows-1252", "80 81 9D 9F A0 FF", "\u20AC\u0081\u009D\u0178\u00A0\u00FF")]
    [InlineData("iso-8859-7", "A1 A4 AE FF", "\u2018\u20AC\uFFFD\uFFFD")]
    [InlineData("iso-8859-8", "AF E0 A1", "\u00AF\u05D0\uFFFD")]
    [InlineData("iso-8859-8-i", "AF E0 A1", "\u00AF\u05D0\uFFFD")]
    [InlineData("iso-8859-10", "A1 FF", "\u0104\u0138")]
    [InlineData("iso-8859-14", "A1 FF", "\u1E02\u00FF")]
    [InlineData("iso-8859-16", "A4 FF", "\u20AC\u00FF")]
    [InlineData("koi8-u", "AE BE", "\u045E\u040E")]
    [InlineData("macintosh", "BD DB", "\u03A9\u20AC")]
    [InlineData("x-mac-cyrillic", "A2 FF", "\u0490\u20AC")]
    [InlineData("x-user-defined", "7F 80 FF", "\u007F\uF780\uF7FF")]
    [InlineData("replacement", "41 42", "\uFFFD")]
    [InlineData("replacement", "", "")]
    public void SingleBytesAreDecoded(string label, string bytes, string expected)
    {
        CheckText(GetEncoding(label), bytes, expected);
    }

    [Theory]
    [InlineData("00 FE FF", "\0\uFFFD\uFFFD")]
    [InlineData("F0 90 80", "\uFFFD")]
    [InlineData("F0 80 80", "\uFFFD\uFFFD\uFFFD")]
    [InlineData("ED A0 80", "\uFFFD\uFFFD\uFFFD")]
    [InlineData("C3 3C", "\uFFFD<")]
    [InlineData("F0 9F 98 80", "\U0001F600")]
    public void Utf8IsDecoded(string bytes, string expected)
    {
        CheckText(CharacterEncoding.Utf8, bytes, expected);
    }

    [Theory]
    [InlineData("61 00 00 D8 77 00", "a\uFFFDw")]
    [InlineData("00 D8", "\uFFFD")]
    [InlineData("00 D8 00 D8", "\uFFFD\uFFFD")]
    [InlineData("FF DF 00 D8", "\uFFFD\uFFFD")]
    [InlineData("3D D8 00 DE", "\U0001F600")]
    [InlineData("00 00 00", "\0\uFFFD")]
    [InlineData("2A 00 00", "*\uFFFD")]
    [InlineData("00 D8 00", "\uFFFD")]
    [InlineData("00 D8 D8", "\uFFFD")]
    [InlineData("41", "\uFFFD")]
    public void Utf16IsDecoded(string bytes, string expected)
    {
        CheckText(CharacterEncoding.Utf16LittleEndian, bytes, expected);
        if (bytes.Split(' ').Length % 2 == 0)
        {
            var swapped = Convert.FromHexString(bytes.Replace(" ", "", StringComparison.Ordinal)).Chunk(2).SelectMany(unit => unit.Reverse()).ToArray();
            Assert.Equal(expected, CharacterEncodingDecoder.Decode(CharacterEncoding.Utf16BigEndian, swapped));
        }
    }

    [Theory]
    [InlineData("73", "s")]
    [InlineData("80", "\u20AC")]
    [InlineData("FF", "\uFFFD")]
    [InlineData("81", "\uFFFD")]
    [InlineData("81 28", "\uFFFD(")]
    [InlineData("81 40", "\u4E02")]
    [InlineData("81 7E", "\u4E8A")]
    [InlineData("81 7F", "\uFFFD\u007F")]
    [InlineData("81 80", "\u4E90")]
    [InlineData("81 FE", "\u4FA2")]
    [InlineData("81 FF", "\uFFFD")]
    [InlineData("FE 40", "\uFA0C")]
    [InlineData("81 30", "\uFFFD")]
    [InlineData("81 30 81", "\uFFFD")]
    [InlineData("81 30 3C", "\uFFFD0<")]
    [InlineData("81 30 81 3C", "\uFFFD0\uFFFD<")]
    [InlineData("81 35 F4 36", "\u1E3E")]
    [InlineData("81 35 F4 37", "\uE7C7")]
    [InlineData("84 31 A4 39", "\uFFFF")]
    [InlineData("84 31 A5 30", "\uFFFD")]
    [InlineData("8F 39 FE 39", "\uFFFD")]
    [InlineData("90 30 81 30", "\U00010000")]
    [InlineData("E3 32 9A 35", "\U0010FFFF")]
    [InlineData("E3 32 9A 36", "\uFFFD")]
    [InlineData("FE 39 FE 39", "\uFFFD")]
    [InlineData("A6 D9", "\uFE10")]
    [InlineData("FE 59", "\u9FB4")]
    [InlineData("82 35 90 37", "\u9FB4")]
    [InlineData("A3 A0", "\u3000")]
    public void SimplifiedChineseIsDecoded(string bytes, string expected)
    {
        CheckText(CharacterEncoding.Gb18030, bytes, expected);
        CheckText(CharacterEncoding.Gbk, bytes, expected);
    }

    [Theory]
    [InlineData("A4 40", "\u4E00")]
    [InlineData("87 40", "\u43F0")]
    [InlineData("88 62", "\u00CA\u0304")]
    [InlineData("88 64", "\u00CA\u030C")]
    [InlineData("88 A3", "\u00EA\u0304")]
    [InlineData("88 A5", "\u00EA\u030C")]
    [InlineData("8B 40", "\U000233F4")]
    [InlineData("A4", "\uFFFD")]
    [InlineData("80 41", "\uFFFDA")]
    [InlineData("A4 3C", "\uFFFD<")]
    [InlineData("A4 80", "\uFFFD")]
    [InlineData("81 40", "\uFFFD@")]
    public void TraditionalChineseIsDecoded(string bytes, string expected)
    {
        CheckText(CharacterEncoding.Big5, bytes, expected);
    }

    [Theory]
    [InlineData("B0 A1", "\uAC00")]
    [InlineData("81 41", "\uAC02")]
    [InlineData("B0", "\uFFFD")]
    [InlineData("B0 3C", "\uFFFD<")]
    [InlineData("B0 FF", "\uFFFD")]
    [InlineData("C9 41", "\uFFFDA")]
    public void KoreanIsDecoded(string bytes, string expected)
    {
        CheckText(CharacterEncoding.EucKr, bytes, expected);
    }

    [Theory]
    [InlineData("82 A0", "\u3042")]
    [InlineData("80 A1 DF", "\u0080\uFF61\uFF9F")]
    [InlineData("F0 40 F9 FC", "\uE000\uE757")]
    [InlineData("81", "\uFFFD")]
    [InlineData("A0", "\uFFFD")]
    [InlineData("82 3C", "\uFFFD<")]
    [InlineData("82 FD", "\uFFFD")]
    public void ShiftJisIsDecoded(string bytes, string expected)
    {
        CheckText(CharacterEncoding.ShiftJis, bytes, expected);
    }

    [Theory]
    [InlineData("B0", "\uFFFD")]
    [InlineData("B0 B5 B0", "\u5727\uFFFD")]
    [InlineData("B0 B0 B0", "\u65ED\uFFFD")]
    [InlineData("FF", "\uFFFD")]
    [InlineData("B0 B5 91", "\u5727\uFFFD")]
    [InlineData("B0 31", "\uFFFD1")]
    [InlineData("B0 FF", "\uFFFD")]
    [InlineData("B0 A0", "\uFFFD")]
    [InlineData("A2 B9", "\uFFFD")]
    [InlineData("8E A1 8E E0", "\uFF61\uFFFD")]
    [InlineData("8F A2 20 A1 A1", "\uFFFD \u3000")]
    [InlineData("8F A2 A0 A1 A1", "\uFFFD\u3000")]
    [InlineData("8F A2 FF B0 A1", "\uFFFD\u4E9C")]
    [InlineData("8F A2 AF A1 A1", "\u02D8\u3000")]
    [InlineData("8F B0 A1", "\u4E02")]
    [InlineData("8F B0", "\uFFFD")]
    [InlineData("8F B0 3C", "\uFFFD<")]
    [InlineData("8F 3C", "\uFFFD<")]
    public void EucJpIsDecoded(string bytes, string expected)
    {
        CheckText(CharacterEncoding.EucJp, bytes, expected);
    }

    [Theory]
    [InlineData("1B 24", "\uFFFD$")]
    [InlineData("1B 24 50", "\uFFFD$P")]
    [InlineData("1B 28 42 50", "P")]
    [InlineData("1B 28 42 1B 28 42 50", "\uFFFDP")]
    [InlineData("50 1B 28 42 50", "PP")]
    [InlineData("5C 5D 7E", "\\]~")]
    [InlineData("0D 0E 0F 10", "\u000D\uFFFD\uFFFD\u0010")]
    [InlineData("1B 28 4A 5C 5D 7E", "\u00A5]\u203E")]
    [InlineData("1B 28 4A 0D 0E 0F 10", "\u000D\uFFFD\uFFFD\u0010")]
    [InlineData("1B 28 4A 1B 1B 28 49 50", "\uFFFD\uFF90")]
    [InlineData("1B 28 49 50", "\uFF90")]
    [InlineData("1B 28 49 1B 24 40 50 50", "\uFFFD\u4F69")]
    [InlineData("1B 28 49 1B 50", "\uFFFD\uFF90")]
    [InlineData("1B 28 49 1B 24 50", "\uFFFD\uFF64\uFF90")]
    [InlineData("1B 28 49 0D 0E 0F 10", "\uFFFD\uFFFD\uFFFD\uFFFD")]
    [InlineData("1B 24 40 50 50", "\u4F69")]
    [InlineData("1B 24 42 1B 50 50", "\uFFFD\u4F69")]
    [InlineData("1B 24 40 1B 24 40", "\uFFFD")]
    [InlineData("1B 24 40 1B 24 50 50", "\uFFFD\u3070\uFFFD")]
    [InlineData("1B 24 40 50 1B 24 40 50 50", "\uFFFD\u4F69")]
    [InlineData("1B 24 40 20 50", "\uFFFD\uFFFD")]
    [InlineData("1B 24 40 50 20", "\uFFFD")]
    [InlineData("50 1B", "P\uFFFD")]
    [InlineData("50 1B 50", "P\uFFFDP")]
    [InlineData("50 1B 24 42", "P")]
    public void Iso2022JpIsDecoded(string bytes, string expected)
    {
        CheckText(CharacterEncoding.Iso2022Jp, bytes, expected);
    }

    // The number of characters in each table, to notice a damaged data file.
    [Fact]
    public void TheTablesAreComplete()
    {
        Assert.Equal(7_724, CountCharacters(EncodingIndex.Jis0208));
        Assert.Equal(6_067, CountCharacters(EncodingIndex.Jis0212));
        Assert.Equal(17_048, CountCharacters(EncodingIndex.EucKr));
        Assert.Equal(18_590, CountCharacters(EncodingIndex.Big5));
        Assert.Equal(23_940, CountCharacters(EncodingIndex.Gb18030));
    }

    [Fact]
    public void AnyBytesProduceValidText()
    {
        var random = new Random(1);
        foreach (var encoding in Enum.GetValues<CharacterEncoding>())
        {
            for (var i = 0; i < RandomCount; i++)
            {
                var bytes = new byte[random.Next(MaximumRandomLength)];
                random.NextBytes(bytes);
                var text = CharacterEncodingDecoder.Decode(encoding, bytes);
                Assert.True(text.EnumerateRunes().Count(rune => rune == Rune.ReplacementChar) == text.Count(character => character is '\uFFFD'), $"{encoding}: {Convert.ToHexString(bytes)}");
            }
        }
    }

    // Hiding a byte below 0x80 would change the tree, for example if it is a less-than sign.
    [Theory]
    [InlineData("utf-8")]
    [InlineData("gbk")]
    [InlineData("gb18030")]
    [InlineData("big5")]
    [InlineData("euc-jp")]
    [InlineData("shift_jis")]
    [InlineData("euc-kr")]
    public void ALessThanSignIsNeverHidden(string label)
    {
        var encoding = GetEncoding(label);
        for (var first = 0x80; first <= 0xFF; first++)
        {
            for (var second = 0x80; second <= 0xFF; second++)
            {
                Assert.EndsWith("<", CharacterEncodingDecoder.Decode(encoding, [(byte)first, (byte)'<']));
                Assert.EndsWith("<", CharacterEncodingDecoder.Decode(encoding, [(byte)first, (byte)second, (byte)'<']));
            }
        }
    }

    private static CharacterEncoding GetEncoding(string label)
    {
        var encoding = EncodingRegistry.FindEncoding(label);
        Assert.NotNull(encoding);
        return encoding.Value;
    }

    private static int CountCharacters(EncodingIndex index)
    {
        return Enumerable.Range(0, char.MaxValue).Count(position => index.Find(position, out _));
    }

    private static void CheckText(CharacterEncoding encoding, string bytes, string expected)
    {
        var values = Convert.FromHexString(bytes.Replace(" ", "", StringComparison.Ordinal));
        Assert.Equal(expected, CharacterEncodingDecoder.Decode(encoding, values));
    }
}
