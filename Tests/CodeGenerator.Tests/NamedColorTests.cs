using System.IO;
using System.Linq;
using Xunit;

namespace HyperText.CodeGenerator.Tests;

public sealed class NamedColorTests
{
    [Fact]
    public void ColorsAreRead()
    {
        using var scratch = new ScratchDirectory();
        var path = scratch.AddFile("colors.txt", "# a comment\nblue 0000FF\nred FF0000\n");
        var colors = NamedColorReader.Read(path);
        Assert.Equal(["blue", "red"], colors.Select(color => color.Name));
        Assert.Equal(["0000FF", "FF0000"], colors.Select(color => color.Digits));
    }

    [Theory]
    [InlineData("red\n", ":1: A line needs a name in lower case and a color")]
    [InlineData("Red FF0000\n", ":1: A line needs a name in lower case and a color")]
    [InlineData("red FF0000 x\n", ":1: A line needs a name in lower case and a color")]
    [InlineData("red F00\n", ":1: 'F00' is not a color of 6 hexadecimal digits")]
    [InlineData("red ff0000\n", ":1: 'ff0000' is not a color of 6 hexadecimal digits")]
    [InlineData("red FF0000\nblue 0000FF\n", ":2: 'blue' does not come after 'red'")]
    [InlineData("red FF0000\nred FF0000\n", ":2: 'red' does not come after 'red'")]
    public void AnInvalidLineIsReportedWithItsNumber(string text, string expected)
    {
        using var scratch = new ScratchDirectory();
        var path = scratch.AddFile("colors.txt", text);
        var exception = Assert.Throws<InvalidDataException>(() => NamedColorReader.Read(path));
        Assert.Contains(expected, exception.Message);
    }
}
