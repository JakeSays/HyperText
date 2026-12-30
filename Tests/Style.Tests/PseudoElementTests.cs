using HyperText.Css.Selectors;
using Xunit;

namespace HyperText.Style.Tests;

public sealed class PseudoElementTests
{
    [Fact]
    public void PartInheritsFromElement()
    {
        using var document = new StyledDocument("<style>p{color:red}p::before{content:'a';font-weight:bold}</style><p id=t>x");

        Assert.Equal("\"a\"", document.FindPartValue("t", CssPseudoElement.Before, "content"));
        Assert.Equal("rgb(255, 0, 0)", document.FindPartValue("t", CssPseudoElement.Before, "color"));
        Assert.Equal("700", document.FindPartValue("t", CssPseudoElement.Before, "font-weight"));
        Assert.Equal("400", document.GetValue("t", "font-weight"));
    }

    [Fact]
    public void PartWithoutRuleHasNoStyle()
    {
        using var document = new StyledDocument("<p id=t>x");

        Assert.Null(document.FindPartValue("t", CssPseudoElement.Before, "content"));
    }

    [Fact]
    public void PartWithoutContentDoesNotExist()
    {
        using var document = new StyledDocument("<style>p::after{color:red}</style><p id=t>x");

        Assert.Equal("none", document.FindPartValue("t", CssPseudoElement.After, "content"));
    }

    // A letter and a line are only text, so they do not have a position or a size.
    [Fact]
    public void FirstLetterAndLineIgnoreMostProperties()
    {
        using var document = new StyledDocument(
            "<style>p::first-letter,p::first-line{color:red;position:absolute;width:5px;margin-left:3px;font-size:30px}</style><p id=t>x");

        Assert.Equal("rgb(255, 0, 0)", document.FindPartValue("t", CssPseudoElement.FirstLetter, "color"));
        Assert.Equal("30px", document.FindPartValue("t", CssPseudoElement.FirstLetter, "font-size"));
        Assert.Equal("3px", document.FindPartValue("t", CssPseudoElement.FirstLetter, "margin-left"));
        Assert.Equal("static", document.FindPartValue("t", CssPseudoElement.FirstLetter, "position"));
        Assert.Equal("auto", document.FindPartValue("t", CssPseudoElement.FirstLetter, "width"));
        Assert.Equal("0px", document.FindPartValue("t", CssPseudoElement.FirstLine, "margin-left"));
        Assert.Equal("30px", document.FindPartValue("t", CssPseudoElement.FirstLine, "font-size"));
    }

    [Fact]
    public void ListItemAlwaysHasMarker()
    {
        using var document = new StyledDocument("<ul style='text-align:right'><li id=t style='color:red'>x</ul><p id=u>x");

        Assert.Equal("rgb(255, 0, 0)", document.FindPartValue("t", CssPseudoElement.Marker, "color"));
        Assert.Equal("tabular-nums", document.FindPartValue("t", CssPseudoElement.Marker, "font-variant-numeric"));
        Assert.Equal("start", document.FindPartValue("t", CssPseudoElement.Marker, "text-align"));
        Assert.Equal("inline-block", document.FindPartValue("t", CssPseudoElement.Marker, "display"));
        Assert.Null(document.FindPartValue("u", CssPseudoElement.Marker, "color"));
    }

    [Fact]
    public void MarkerInsideOfTextIsInline()
    {
        using var document = new StyledDocument("<style>li::marker{color:blue;width:9px}</style><ul><li id=t style='list-style-position:inside'>x</ul>");

        Assert.Equal("inline", document.FindPartValue("t", CssPseudoElement.Marker, "display"));
        Assert.Equal("rgb(0, 0, 255)", document.FindPartValue("t", CssPseudoElement.Marker, "color"));
        Assert.Equal("auto", document.FindPartValue("t", CssPseudoElement.Marker, "width"));
    }

    // Both parts have the same declarations, but only one of them supports all of them.
    [Fact]
    public void SharedRuleHasOwnResultForEachPart()
    {
        using var document = new StyledDocument("<style>p::before,p::first-line{content:'a';width:7px}</style><p id=t>x");

        Assert.Equal("7px", document.FindPartValue("t", CssPseudoElement.Before, "width"));
        Assert.Equal("auto", document.FindPartValue("t", CssPseudoElement.FirstLine, "width"));
    }

    [Fact]
    public void QuotesOfElementHaveContent()
    {
        using var document = new StyledDocument("<q id=t>x</q>");

        Assert.Equal("open-quote", document.FindPartValue("t", CssPseudoElement.Before, "content"));
        Assert.Equal("close-quote", document.FindPartValue("t", CssPseudoElement.After, "content"));
    }
}
