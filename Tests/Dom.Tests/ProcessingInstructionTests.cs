using System.Linq;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class ProcessingInstructionTests
{
    private readonly Document _document = new();

    [Theory]
    [InlineData("name=\"a\"", "name:a")]
    [InlineData(" name = 'a' \n b=\"\"", "name:a|b:")]
    [InlineData("a=\"&lt;&amp;&#65;&#x1F600;&quot;\"", "a:<&A\U0001F600\"")]
    [InlineData("a=\"1\t2\"", "a:1 2")]
    [InlineData("\u00E9.-1=\"x\" x:y=\"z\"", "\u00E9.-1:x|x:y:z")]
    [InlineData("xmlns=\"u\" xmlns:p=\"u\" a=\"b\"", "a:b")]
    [InlineData("", "")]
    public void TheDataCanContainAttributes(string data, string expected)
    {
        Assert.Equal(expected, Describe(data));
    }

    [Theory]
    [InlineData("name=a")]
    [InlineData("name")]
    [InlineData("a=\"1\"b=\"2\"")]
    [InlineData("a=\"1\" a=\"2\"")]
    [InlineData("a=\"1\" 2")]
    [InlineData("a=\"1")]
    [InlineData("a=\"<\"")]
    [InlineData("a=\"&copy;\"")]
    [InlineData("a=\"&\"")]
    [InlineData("a=\"&#0;\"")]
    [InlineData("a=\"\u0001\"")]
    [InlineData("1=\"a\"")]
    public void AfterAMistakeThereAreNoAttributes(string data)
    {
        Assert.Equal("", Describe(data));
    }

    [Fact]
    public void NewDataHasNewAttributes()
    {
        var instruction = _document.CreateProcessingInstruction("marker", "name=\"a\"");
        Assert.Equal("a", instruction.GetAttribute("name"));
        Assert.Null(instruction.GetAttribute("Name"));
        instruction.Data = "name=\"b\"";
        Assert.Equal("b", instruction.GetAttribute("name"));
    }

    private string Describe(string data)
    {
        var instruction = _document.CreateProcessingInstruction("marker", data);
        return string.Join('|', instruction.Attributes.Select(attribute => $"{attribute.Key}:{attribute.Value}"));
    }
}
