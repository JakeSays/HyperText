using Xunit;

namespace HyperText.Style.Tests;

// Layers, nested rules, and style sheets that are a part of their address
public sealed class CascadeLayerTests
{
    // An important declaration goes back to the layers that are below for usual declarations, too.
    [Theory]
    [InlineData("@layer { p { width: 1px } } @layer { p { width: revert-layer } }", "1px")]
    [InlineData("@layer { p { width: 1px } } @layer { p { width: 2px; width: revert-layer } } @layer { p { height: 3px } }", "1px")]
    [InlineData("@layer { p { width: 1px } } @layer { p { width: revert-layer !important } } @layer { p { width: 3px !important } }", "1px")]
    [InlineData("@layer { p { width: revert-layer !important } } @layer { p { width: 3px !important } }", "auto")]
    [InlineData("@layer { p { width: 1px } } p { width: revert-layer !important }", "1px")]
    public void RevertsToLowerLayer(string sheet, string expected)
    {
        using var document = new StyledDocument($"<style>{sheet}</style><p id=p>text</p>");

        Assert.Equal(expected, document.GetValue("p", "width"));
    }

    [Theory]

    // A part of an element does not count for the weight of "&".
    [InlineData("p { width: 1px } *, ::before { & * { width: 2px } }", "1px")]
    [InlineData("p { width: 1px } *, .x { & * { width: 2px } }", "2px")]

    // A search does not start another one.
    [InlineData("p { width: 1px } b:has(i) { :has(> &) { width: 2px } }", "1px")]
    [InlineData("p { width: 1px } b { :has(> &) { width: 2px } }", "2px")]
    public void NestedRulesHaveLimits(string sheet, string expected)
    {
        using var document = new StyledDocument($"<style>{sheet}</style><p id=p><b><i>text</i></b></p>");

        Assert.Equal(expected, document.GetValue("p", "width"));
    }

    [Theory]
    [InlineData("data:text/css,p{width:1px}")]
    [InlineData("data:text/css;base64,cHt3aWR0aDoxcHh9")]
    [InlineData("data:text/css;charset=utf-16le;base64,cAB7AHcAaQBkAHQAaAA6ADEAcAB4AH0A")]
    [InlineData("data:text/css,@import%20'data:text/css,p%257bwidth:1px%257d';")]
    public void AddressContainsSheet(string address)
    {
        using var document = new StyledDocument($"<link rel=stylesheet href=\"{address}\"><p id=p>text</p>");

        Assert.Equal("1px", document.GetValue("p", "width"));
        Assert.Empty(document.Engine.ExternalSheets.MissingAddresses);
    }
}
