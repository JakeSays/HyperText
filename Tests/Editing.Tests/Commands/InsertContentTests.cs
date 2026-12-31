using HyperText.Editing.Commands;
using Xunit;

namespace HyperText.Editing.Tests.Commands;

public sealed class InsertContentTests
{
    [Theory]
    [InlineData("<div>a[]b</div>", "<b>x</b>", "<div>a<b>x[]</b>b</div>")]
    [InlineData("<div>a[b]c</div>", "x<i>y</i>", "<div>ax<i>y[]</i>c</div>")]
    [InlineData("<div>a []b</div>", "x", "<div>a x[]b</div>")]
    [InlineData("<div>[]<br></div>", "x", "<div>x[]</div>")]
    [InlineData("<div>a[]</div>", "<a href=\"y\">x</a>", "<div>a<a href=\"y\">x[]</a></div>")]
    [InlineData("<div><a href=\"y\">a[]</a></div>", "x", "<div><a href=\"y\">a</a>x[]</div>")]
    [InlineData("<div><a href=\"y\">a[]b</a></div>", "<a href=\"z\">x</a>", "<div><a href=\"y\">a</a><a href=\"z\">x[]</a><a href=\"y\">b</a></div>")]
    [InlineData("<div><a name=\"y\">a[]b</a></div>", "<a href=\"z\">x</a>", "<div><a name=\"y\">a</a><a href=\"z\">x[]</a><a name=\"y\">b</a></div>")]
    [InlineData("<div>a[]b</div>", "<img src=\"y\">", "<div>a<img src=\"y\">[]b</div>")]
    [InlineData("[]", "x", "<div>x[]</div>")]
    public void InsertsPartsOfALine(string markup, string content, string expected)
    {
        EditedMessage.Check(markup, expected, new InsertContentCommand(content));
    }

    // The first and the last paragraph join the line with the caret.
    [Theory]
    [InlineData("<div>a[]b</div>", "<p>x</p>", "<div>ax[]b</div>")]
    [InlineData("<div>a[]b</div>", "<p>x</p><p>y</p>", "<div>ax</div><p>y[]b</p>")]
    [InlineData("<div>a[]b</div>", "<p>x</p><p>y</p><p>z</p>", "<div>ax</div><p>y</p><p>z[]b</p>")]
    [InlineData("<div>a[]</div>", "<p>x</p><p>y</p>", "<div>ax</div><p>y[]</p>")]
    [InlineData("<div>[]b</div>", "<p>x</p><p>y</p>", "<p>x</p><p>y[]b</p>")]
    [InlineData("<div>[]<br></div>", "<h1>x</h1>", "<h1>x[]</h1>")]
    [InlineData("<div>a</div><div>[]<br></div><div>b</div>", "<p>x</p>\n<p>y</p>", "<div>a</div><p>x</p><p>y[]</p><div>b</div>")]
    [InlineData("<div>a[b</div><div>c]d</div>", "<p>x</p><p>y</p>", "<div>ax</div><p>y[]d</p>")]
    [InlineData("<div>a[]</div>", "x<p>y</p>z", "<div>ax</div><p>y</p><div>z[]</div>")]
    [InlineData("<p style=\"color: red\">a[]</p>", "x<p>y</p>z", "<p style=\"color: red\">ax</p><p>y</p><p style=\"color: red\">z[]</p>")]
    [InlineData("[]", "<p>x</p>", "<p>x[]</p>")]
    [InlineData("[]", "<div class=\"y\"></div><p>x</p>", "<div class=\"y\"></div><p>x[]</p>")]
    [InlineData(
        "<a href=\"y\"><p>a[]b</p></a>",
        "<p>c</p><p><a href=\"z\">x</a></p>",
        "<p><a href=\"y\">a</a>c</p><p><a href=\"z\">x[]</a><a href=\"y\">b</a></p>")]
    public void InsertsParagraphs(string markup, string content, string expected)
    {
        EditedMessage.Check(markup, expected, new InsertContentCommand(content));
    }

    // A link around whole paragraphs moves into their lines, so that the line with the caret stays
    // a single one.
    [Theory]
    [InlineData(
        "<a href=\"y\"><p>a[]b</p></a>",
        "<a href=\"z\">x</a>",
        "<p><a href=\"y\">a</a><a href=\"z\">x[]</a><a href=\"y\">b</a></p>")]
    [InlineData(
        "<a href=\"y\"><p>a[]</p></a>",
        "<a href=\"z\">x</a>",
        "<p><a href=\"y\">a</a><a href=\"z\">x[]</a></p>")]
    [InlineData(
        "<a href=\"y\" id=\"i\" style=\"color: red\"><p>c</p>\n<p>a[]b</p>d<br>e</a>",
        "1<a href=\"z\">x</a>2",
        "<p><a href=\"y\" style=\"color: red\" id=\"i\">c</a></p>\n<p><a href=\"y\" style=\"color: red\">a</a>1<a href=\"z\">x</a>2[]"
            + "<a href=\"y\" style=\"color: red\">b</a></p><a href=\"y\" style=\"color: red\">d<br>e</a>")]
    [InlineData(
        "<a href=\"y\"><b><div>a[]b</div></b><img src=\"i\"></a>",
        "<a href=\"z\">x</a>",
        "<b><div><a href=\"y\">a</a><a href=\"z\">x[]</a><a href=\"y\">b</a></div></b><a href=\"y\"><img src=\"i\"></a>")]
    [InlineData(
        "<a href=\"y\"><table><tbody><tr><td>c</td><td>a[]b</td></tr></tbody></table></a>",
        "<a href=\"z\">x</a>",
        "<table><tbody><tr><td><a href=\"y\">c</a></td><td><a href=\"y\">a</a><a href=\"z\">x[]</a><a href=\"y\">b</a></td></tr></tbody></table>")]
    // Content that lacks links leaves the old link as it is.
    [InlineData("<a href=\"y\"><p>a[]b</p></a>", "x", "<a href=\"y\"><p>ax[]b</p></a>")]
    public void LinkMovesIntoLines(string markup, string content, string expected)
    {
        EditedMessage.Check(markup, expected, new InsertContentCommand(content));
    }

    // A single paragraph only becomes a part of the line.
    [Theory]
    [InlineData("<h1>[]b</h1>", "<p>x</p>", "<h1>x[]b</h1>")]
    [InlineData("<h1>a[]</h1>", "<p>x</p>", "<h1>ax[]</h1>")]
    [InlineData("<div>[]b</div>", "<h1>x</h1>", "<div>x[]b</div>")]
    [InlineData("<div style=\"color: red\">[]b</div>", "<p>x</p>", "<div style=\"color: red\">x[]b</div>")]
    [InlineData("<div>[]b</div>", "<p style=\"color: red\">x</p>", "<div><span style=\"color: rgb(255, 0, 0)\">x[]</span>b</div>")]
    [InlineData("<div>a[]b</div>", "<p style=\"color: red\">x <b>y</b></p>", "<div>a<span style=\"color: rgb(255, 0, 0)\">x <b>y[]</b></span>b</div>")]
    [InlineData("<div style=\"color: red\">a[]b</div>", "<p style=\"color: red\">x</p>", "<div style=\"color: red\">ax[]b</div>")]
    [InlineData("<div>[]b</div>", "<p>x<br>y</p>", "<div>x<br>y[]b</div>")]
    [InlineData("<ul><li>[]b</li></ul>", "<p>x</p>", "<ul><li>x[]b</li></ul>")]
    [InlineData("<div>[]b</div>", "<ul><li>x</li></ul>", "<ul><li>x[]b</li></ul>")]
    public void InsertsAParagraphIntoALine(string markup, string content, string expected)
    {
        EditedMessage.Check(markup, expected, new InsertContentCommand(content));
    }

    // The formats that a block defines stay with its text.
    [Theory]
    [InlineData(
        "<div style=\"color: red\">a[]b</div>",
        "<p>x</p><p>y</p>",
        "<div style=\"color: red\">ax</div><p>y[]<span style=\"color: rgb(255, 0, 0)\">b</span></p>")]
    [InlineData(
        "<div>a[]b</div>",
        "<p style=\"color: red\">x</p><p style=\"color: red\">y</p>",
        "<div>a<span style=\"color: rgb(255, 0, 0)\">x</span></div><p style=\"color: red\">y[]<span style=\"color: rgb(0, 0, 0)\">b</span></p>")]
    [InlineData(
        "<div style=\"font-weight: bold\"><div>a[]<i>b</i><br></div></div>",
        "<p>x</p><p style=\"font-weight: normal\">y</p>",
        "<div style=\"font-weight: bold\"><div>ax</div><p style=\"font-weight: normal\">y[]<span style=\"font-weight: bold\"><i>b</i></span></p></div>")]
    public void KeepsTheFormatsOfBlocks(string markup, string content, string expected)
    {
        EditedMessage.Check(markup, expected, new InsertContentCommand(content));
    }

    [Theory]
    [InlineData("<div>a[]</div>", "<ul><li>x</li><li>y</li></ul>", "<div>ax</div><ul><li>y[]</li></ul>")]
    [InlineData("<div>[]<br></div>", "<ul><li>x</li><li>y</li></ul>", "<ul><li>x</li><li>y[]</li></ul>")]
    [InlineData("<ul><li>a</li><li>[]<br></li></ul>", "<ul><li>x</li><li>y</li></ul>", "<ul><li>a</li><li>x</li><li>y[]</li></ul>")]
    [InlineData("<ul><li>a[]b</li></ul>", "<p>x</p><p>y</p>", "<ul><li>ax</li><li>y[]b</li></ul>")]
    [InlineData("<ul><li>[]<br></li></ul>", "<p>x</p><p>y</p>", "<ul><li>x</li><li>y[]</li></ul>")]
    public void InsertsLists(string markup, string content, string expected)
    {
        EditedMessage.Check(markup, expected, new InsertContentCommand(content));
    }

    // Nothing can be in the same line as a table, so the user goes on in the line below.
    [Theory]
    [InlineData(
        "<div>a[]b</div>",
        "<table><tbody><tr><td>x</td></tr></tbody></table>",
        "<div>a</div><table><tbody><tr><td>x</td></tr></tbody></table><div>[]b</div>")]
    [InlineData(
        "<div>[]<br></div>",
        "<table><tbody><tr><td>x</td></tr></tbody></table>",
        "<table><tbody><tr><td>x</td></tr></tbody></table><div>[]<br></div>")]
    [InlineData(
        "<table><tbody><tr><td>a[]</td></tr></tbody></table>",
        "<p>x</p><p>y</p>",
        "<table><tbody><tr><td>ax<p>y[]</p></td></tr></tbody></table>")]
    [InlineData("<div>a[]b</div>", "<hr>", "<div>a</div><hr><div>[]b</div>")]
    [InlineData("<div>a</div><div>[]<br></div>", "<hr>", "<div>a</div><hr><div>[]<br></div>")]
    public void InsertsTables(string markup, string content, string expected)
    {
        EditedMessage.Check(markup, expected, new InsertContentCommand(content));
    }

    [Theory]
    [InlineData("<pre>a[]b</pre>", "<p>x</p><p>y</p>", "<pre>ax<br>y[]b</pre>")]
    [InlineData("<pre>a[]b</pre>", "<b>x</b>", "<pre>ax[]b</pre>")]
    [InlineData("<pre>a[]b</pre>", "<p>x\n  y<img src=\"z\"></p>\n", "<pre>ax y<img src=\"z\">[]b</pre>")]
    public void InsertsTextIntoPreformattedText(string markup, string content, string expected)
    {
        EditedMessage.Check(markup, expected, new InsertContentCommand(content));
    }

    [Theory]
    [InlineData(
        "<div style=\"font-size: 12px\">a[]</div>",
        "<span style=\"color: red; font-size: 12px\">x</span><span style=\"font-size: 9pt\">y</span>",
        "<div style=\"font-size: 12px\">a<span style=\"color: red\">x</span>y[]</div>")]
    [InlineData("<div>a[]</div>", "<h1 style=\"font-weight: normal\">x</h1><h1 style=\"font-weight: normal\">y</h1>", "<div>ax</div><h1 style=\"font-weight: normal\">y[]</h1>")]
    public void LeavesOutTheFormatsOfTheDestination(string markup, string content, string expected)
    {
        EditedMessage.Check(markup, expected, new InsertContentCommand(content));
    }

    // A quote is not split, because the content belongs to it.
    [Fact]
    public void InsertsIntoAQuote()
    {
        const string Markup = "<blockquote><p>a[]b</p></blockquote>";
        const string Expected = "<blockquote><p>ax</p><p>y[]b</p></blockquote>";
        EditedMessage.Check(Markup, Expected, new InsertContentCommand("<p>x</p><p>y</p>"));
    }
}
