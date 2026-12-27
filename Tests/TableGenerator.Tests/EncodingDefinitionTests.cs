using System.Globalization;
using System.IO;
using System.Linq;
using Xunit;

namespace Std.Html.TableGenerator.Tests;

public sealed class EncodingDefinitionTests
{
    private const int LinesPerTable = 8;

    [Fact]
    public void EncodingsAreRead()
    {
        using var scratch = new ScratchDirectory();
        var path = scratch.AddFile("labels.txt", "# a comment\nUtf8 UTF-8 utf-8 utf8\nGbk GBK gbk\n");
        var definitions = EncodingDefinitionReader.Read(path);
        Assert.Equal(["Utf8", "Gbk"], definitions.Select(definition => definition.Identifier));
        Assert.Equal(["UTF-8", "GBK"], definitions.Select(definition => definition.Name));
        Assert.Equal(["utf-8", "utf8"], definitions[0].Labels);
    }

    [Theory]
    [InlineData("Utf8 UTF-8\n", ":1: A line needs an enum value")]
    [InlineData("Utf-8 UTF-8 utf-8\n", ":1: A line needs an enum value")]
    [InlineData("Utf8 UTF-8 UTF-8\n", ":1: 'UTF-8' is not a label in lower case")]
    [InlineData("Utf8 UTF-8 utf-8\nGbk GBK gbk utf-8\n", ":2: 'utf-8' occurs twice")]
    public void AnInvalidEncodingIsReportedWithItsLineNumber(string text, string expected)
    {
        using var scratch = new ScratchDirectory();
        var path = scratch.AddFile("labels.txt", text);
        var exception = Assert.Throws<InvalidDataException>(() => EncodingDefinitionReader.Read(path));
        Assert.Contains(expected, exception.Message);
    }

    [Fact]
    public void SingleByteTablesAreRead()
    {
        using var scratch = new ScratchDirectory();
        var path = scratch.AddFile("indexes.txt", $"# a comment\n{CreateTable("First", LinesPerTable)}{CreateTable("Second", LinesPerTable)}");
        var indexes = SingleByteIndexReader.Read(path);
        Assert.Equal(["First", "Second"], indexes.Select(index => index.EncodingIdentifier));
        Assert.Equal(128, indexes[0].Characters.Length);
        Assert.Equal('\u0180', indexes[0].Characters[0]);
        Assert.Equal('\u01FF', indexes[1].Characters[^1]);
    }

    [Theory]
    [InlineData(1, 0, "The table of First is incomplete")]
    [InlineData(LinesPerTable, 7, "The table of Second is incomplete")]
    [InlineData(3, LinesPerTable, ":4: The table of First is incomplete")]
    [InlineData(LinesPerTable + 1, 0, ":9: A line needs an enum value, 80 and 16 characters")]
    public void AnIncompleteTableIsReported(int firstLineCount, int secondLineCount, string expected)
    {
        using var scratch = new ScratchDirectory();
        var path = scratch.AddFile("indexes.txt", CreateTable("First", firstLineCount) + CreateTable("Second", secondLineCount));
        var exception = Assert.Throws<InvalidDataException>(() => SingleByteIndexReader.Read(path));
        Assert.Contains(expected, exception.Message);
    }

    [Theory]
    [InlineData("0180", "x", "'x' is not a hexadecimal character")]
    [InlineData("0180", "10000", "'10000' is not a hexadecimal character")]
    [InlineData(" 0180", "", "A line needs an enum value")]
    [InlineData("First 80", "First 81", "A line needs an enum value")]
    public void AnInvalidTableLineIsReported(string oldText, string newText, string expected)
    {
        using var scratch = new ScratchDirectory();
        var path = scratch.AddFile("indexes.txt", CreateTable("First", LinesPerTable).Replace(oldText, newText));
        var exception = Assert.Throws<InvalidDataException>(() => SingleByteIndexReader.Read(path));
        Assert.Contains($":1: {expected}", exception.Message);
    }

    // Every byte has the character that is 0x100 higher.
    private static string CreateTable(string identifier, int lineCount)
    {
        var lines = Enumerable.Range(0, lineCount).Select(line =>
        {
            var start = 0x80 + 16 * line;
            var characters = Enumerable.Range(start + 0x100, 16).Select(character => character.ToString("X4", CultureInfo.InvariantCulture));
            return $"{identifier} {start:X2} {string.Join(' ', characters)}\n";
        });
        return string.Concat(lines);
    }
}
