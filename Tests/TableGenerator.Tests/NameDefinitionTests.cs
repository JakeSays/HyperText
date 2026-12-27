using System.IO;
using System.Linq;
using Xunit;

namespace Std.Html.TableGenerator.Tests;

public sealed class NameDefinitionTests
{
    [Theory]
    [InlineData("a", "A")]
    [InlineData("h1", "H1")]
    [InlineData("blockquote", "Blockquote")]
    [InlineData("http-equiv", "HttpEquiv")]
    [InlineData("foreignObject", "ForeignObject")]
    [InlineData("annotation-xml", "AnnotationXml")]
    public void TheIdentifierIsPascalCase(string name, string expected)
    {
        var definition = new NameDefinition(name);
        Assert.Equal(name, definition.Name);
        Assert.Equal(expected, definition.Identifier);
    }

    [Fact]
    public void CommentsAndEmptyLinesAreSkipped()
    {
        using var scratch = new ScratchDirectory();
        var path = scratch.AddFile("list.txt", "# a comment\n\na\nb-c\n# another\nd\n");
        var definitions = NameDefinitionReader.Read(path);
        Assert.Equal(["a", "b-c", "d"], definitions.Select(definition => definition.Name));
    }

    [Theory]
    [InlineData("b\na\n", ":2: 'a' does not come after 'b'")]
    [InlineData("a\na\n", ":2: 'a' does not come after 'a'")]
    [InlineData("a\nb c\n", ":2: 'b c' has characters")]
    [InlineData("1a\n", ":1: '1a' has characters")]
    [InlineData(" a\n", ":1: ' a' has characters")]
    public void AnInvalidLineIsReportedWithItsNumber(string text, string expected)
    {
        using var scratch = new ScratchDirectory();
        var path = scratch.AddFile("list.txt", text);
        var exception = Assert.Throws<InvalidDataException>(() => NameDefinitionReader.Read(path));
        Assert.Contains(expected, exception.Message);
    }
}
