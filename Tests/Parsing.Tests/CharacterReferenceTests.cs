using System.Text;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class CharacterReferenceTests
{
    // The ampersand in front of the text is left out.
    [Theory]
    [InlineData("amp;", 4, "&")]
    [InlineData("amp", 3, "&")]
    [InlineData("amp b", 3, "&")]
    [InlineData("nbsp;x", 5, "\u00A0")]
    [InlineData("nbspx", 4, "\u00A0")]
    [InlineData("afr;", 4, "\U0001D51E")]
    [InlineData("nvlt;", 5, "<\u20D2")]
    [InlineData("CounterClockwiseContourIntegral;", 32, "\u2233")]
    public void NamesAreReplaced(string text, int length, string expected)
    {
        AssertReference(text, false, length, expected);
        AssertReference(text[..length], true, length, expected);
    }

    // The first case is Blink's own test for incomplete references.
    [Theory]
    [InlineData("am")]
    [InlineData("")]
    [InlineData(" amp;")]
    [InlineData("AmP;")]
    [InlineData("hearts")]
    [InlineData("unknown;")]
    [InlineData("#")]
    [InlineData("#;")]
    [InlineData("#a")]
    [InlineData("#x")]
    [InlineData("#X;")]
    [InlineData("#xg")]
    [InlineData("##65;")]
    [InlineData("#\u0661;")]
    public void OtherTextIsLeftAlone(string text)
    {
        Assert.False(CharacterReferenceReader.Read(text, false, out _));
        Assert.False(CharacterReferenceReader.Read(text, true, out _));
    }

    [Theory]
    [InlineData("notin;", 6, "\u2209")]
    [InlineData("notit;", 3, "\u00AC")]
    [InlineData("noti", 3, "\u00AC")]
    [InlineData("notinva;", 8, "\u2209")]
    [InlineData("notin", 3, "\u00AC")]
    public void TheLongestNameWins(string text, int length, string expected)
    {
        AssertReference(text, false, length, expected);
    }

    [Theory]
    [InlineData("copy=2")]
    [InlineData("copy2")]
    [InlineData("copyright")]
    [InlineData("notit;")]
    public void ParametersInAddressesAreLeftAlone(string text)
    {
        Assert.False(CharacterReferenceReader.Read(text, true, out _));
        Assert.True(CharacterReferenceReader.Read(text, false, out _));
    }

    [Theory]
    [InlineData("copy;=2", 5, "\u00A9")]
    [InlineData("copy&", 4, "\u00A9")]
    [InlineData("copy", 4, "\u00A9")]
    [InlineData("copy\u00E9", 4, "\u00A9")]
    [InlineData("#169=2", 4, "\u00A9")]
    public void OtherReferencesInAttributesAreReplaced(string text, int length, string expected)
    {
        AssertReference(text, true, length, expected);
    }

    [Theory]
    [InlineData("#65;", 4, "A")]
    [InlineData("#65", 3, "A")]
    [InlineData("#65a", 3, "A")]
    [InlineData("#x41;", 5, "A")]
    [InlineData("#X41g", 4, "A")]
    [InlineData("#xAbC;", 6, "\u0ABC")]
    [InlineData("#128512;", 8, "\U0001F600")]
    [InlineData("#0000000000000065;", 18, "A")]
    [InlineData("#10;", 4, "\n")]
    [InlineData("#13;", 4, "\r")]
    [InlineData("#x10FFFF;", 9, "\U0010FFFF")]
    public void NumbersAreReplaced(string text, int length, string expected)
    {
        AssertReference(text, false, length, expected);
        AssertReference(text, true, length, expected);
    }

    [Theory]
    [InlineData("#0;")]
    [InlineData("#xD800;")]
    [InlineData("#xDFFF;")]
    [InlineData("#x110000;")]
    [InlineData("#4294967361;")]
    [InlineData("#99999999999999999999999999999999;")]
    [InlineData("#xFFFFFFFFFFFFFFFFFFFFFFFFFFFF;")]
    public void InvalidNumbersBecomeTheReplacementCharacter(string text)
    {
        AssertReference(text, false, text.Length, "\uFFFD");
    }

    [Theory]
    [InlineData("#128;", "\u20AC")]
    [InlineData("#146;", "\u2019")]
    [InlineData("#x96;", "\u2013")]
    [InlineData("#159;", "\u0178")]
    [InlineData("#129;", "\u0081")]
    [InlineData("#127;", "\u007F")]
    [InlineData("#160;", "\u00A0")]
    public void ControlNumbersHaveTheirWindowsMeaning(string text, string expected)
    {
        AssertReference(text, false, text.Length, expected);
    }

    private static void AssertReference(string text, bool isInAttribute, int length, string expected)
    {
        Assert.True(CharacterReferenceReader.Read(text, isInAttribute, out var reference));
        var actual = new StringBuilder().Append(reference.First);
        if (reference.Second is not '\0')
        {
            actual.Append(reference.Second);
        }

        Assert.Equal(expected, actual.ToString());
        Assert.Equal(length, reference.Length);
    }
}
