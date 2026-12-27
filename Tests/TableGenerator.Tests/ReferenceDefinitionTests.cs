using System.IO;
using System.Linq;
using Xunit;

namespace Std.Html.TableGenerator.Tests;

public sealed class ReferenceDefinitionTests
{
    [Fact]
    public void CodePointsBecomeText()
    {
        using var scratch = new ScratchDirectory();
        var path = scratch.AddFile("list.txt", "# a comment\nafr; U+1D51E\namp U+0026\namp; U+0026\nnvlt; U+003C U+20D2\n");
        var definitions = ReferenceDefinitionReader.Read(path);
        Assert.Equal(["afr;", "amp", "amp;", "nvlt;"], definitions.Select(definition => definition.Name));
        Assert.Equal(["\U0001D51E", "&", "&", "<\u20D2"], definitions.Select(definition => definition.Text));
    }

    [Theory]
    [InlineData("b U+0041\na U+0041\n", ":2: 'a' does not come after 'b'")]
    [InlineData("a U+0041\na U+0042\n", ":2: 'a' does not come after 'a'")]
    [InlineData("a;b U+0041\n", ":1: 'a;b' is not made of letters")]
    [InlineData("; U+0041\n", ":1: ';' is not made of letters")]
    [InlineData("a 0041\n", ":1: '0041' is not a code point")]
    [InlineData("a U+\n", ":1: 'U+' is not a code point")]
    [InlineData("a U+D800\n", ":1: 'U+D800' is not a code point")]
    [InlineData("a\n", ":1: 'a' needs a text of one or two")]
    [InlineData("a U+1D51E U+0041\n", ":1: 'a' needs a text of one or two")]
    public void AnInvalidLineIsReportedWithItsNumber(string text, string expected)
    {
        using var scratch = new ScratchDirectory();
        var path = scratch.AddFile("list.txt", text);
        var exception = Assert.Throws<InvalidDataException>(() => ReferenceDefinitionReader.Read(path));
        Assert.Contains(expected, exception.Message);
    }
}
