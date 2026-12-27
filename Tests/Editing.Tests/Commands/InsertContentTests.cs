using Std.Html.Editing.Commands;
using Xunit;

namespace Std.Html.Editing.Tests.Commands;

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
    public void InsertsParagraphs(string markup, string content, string expected)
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
