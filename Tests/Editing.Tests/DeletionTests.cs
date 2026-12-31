using HyperText.Editing.Commands;
using Xunit;

namespace HyperText.Editing.Tests;

public sealed class DeletionTests
{
    [Theory]
    [InlineData("<div>ab[]c</div>", "<div>a[]c</div>")]
    [InlineData("<div>a[]</div>", "<div>[]<br></div>")]
    [InlineData("<div>a<b>b[]</b></div>", "<div>a[]</div>")]
    [InlineData("<div>a <b>b[]</b></div>", "<div>a&nbsp;[]</div>")]
    [InlineData("<div>a👨‍👩‍👧[]</div>", "<div>a[]</div>")]
    [InlineData("<div>ae\u0301[]</div>", "<div>ae[]</div>")]
    [InlineData("<div>\u0915\u094D\u0937[]</div>", "<div>\u0915\u094D[]</div>")]
    [InlineData("<div>a<img>[]b</div>", "<div>a[]b</div>")]
    [InlineData("<div>a</div><div>[]b</div>", "<div>a[]b</div>")]
    [InlineData("<div>a</div><div>[]<br></div>", "<div>a[]</div>")]
    [InlineData("<div><br></div><div>[]b</div>", "<div>[]b</div>")]
    [InlineData("<div>a<br>[]b</div>", "<div>a[]b</div>")]
    [InlineData("<div>a<br>[]<br></div>", "<div>a[]</div>")]
    [InlineData("a<div>[]b</div>c", "a[]b<br>c")]
    [InlineData("<div>a</div><hr><div>[]b</div>", "<div>a</div><div>[]b</div>")]
    [InlineData("<div>a</div>\n<p>[]b</p>\n<p>c</p>", "<div>a[]b</div>\n<p>c</p>")]
    [InlineData("<div>[]a</div>", "<div>[]a</div>")]
    [InlineData("<table><tbody><tr><td>a</td><td>[]b</td></tr></tbody></table>", "<table><tbody><tr><td>a</td><td>[]b</td></tr></tbody></table>")]
    // A line at the edge of another cell stays.
    [InlineData("<table><tbody><tr><td>a<hr></td><td>[]b</td></tr></tbody></table>", "<table><tbody><tr><td>a<hr></td><td>[]b</td></tr></tbody></table>")]
    [InlineData("a<hr><table><tbody><tr><td>[]b</td></tr></tbody></table>", "a<hr><table><tbody><tr><td>[]b</td></tr></tbody></table>")]
    [InlineData("<table><tbody><tr><td>a</td></tr></tbody></table><div>[]b</div>", "[<table><tbody><tr><td>a</td></tr></tbody></table>]<div>b</div>")]
    [InlineData("<div style=\"display: flex\"><p>a</p><p>b</p></div><div>[]c</div>", "[<div style=\"display: flex\"><p>a</p><p>b</p></div>]<div>c</div>")]
    [InlineData("<table><tbody><tr><td>a</td></tr></tbody></table><div>[]<br></div>", "<table><tbody><tr><td>a[]</td></tr></tbody></table>")]
    public void DeletesBackward(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.DeleteBackward);
    }

    [Theory]
    [InlineData("<div>a[]bc</div>", "<div>a[]c</div>")]
    [InlineData("<div>a[]</div><div>b</div>", "<div>a[]b</div>")]
    [InlineData("<div>[]<br></div><div>b</div>", "<div>[]b</div>")]
    [InlineData("<div>a[]<br>b</div>", "<div>a[]b</div>")]
    [InlineData("<div>a[]e\u0301</div>", "<div>a[]</div>")]
    [InlineData("<div>a[]</div><hr><div>b</div>", "<div>a[]</div><div>b</div>")]
    [InlineData("<div>a[]</div>", "<div>a[]</div>")]
    public void DeletesForward(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.DeleteForward);
    }

    [Theory]
    [InlineData("<div>one two[] three</div>", "<div>one []&nbsp;three</div>")]
    [InlineData("<div>one two []</div>", "<div>one&nbsp;[]</div>")]
    [InlineData("<div>one []two</div>", "<div>[]two</div>")]
    public void DeletesWordBackward(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.DeleteWordBackward);
    }

    [Theory]
    [InlineData("<div>one[] two three</div>", "<div>one[] three</div>")]
    [InlineData("<div>[]one two</div>", "<div>[]&nbsp;two</div>")]
    public void DeletesWordForward(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.DeleteWordForward);
    }

    [Theory]
    [InlineData("<div>a[b</div><div>c]d</div>", "<div>a[]d</div>")]
    [InlineData("<div>a[b</div><p>x</p><hr><div>c]d</div>", "<div>a[]d</div>")]
    [InlineData("<div>[ab</div><p>c]d</p>", "<p>[]d</p>")]
    [InlineData("<div>[ab</div><p>cd]</p>", "<div>[]<br></div>")]
    [InlineData("<div>a[b</div><p>cd]</p>", "<div>a[]</div>")]
    [InlineData("<div><b>a[b</b></div><div><i>c]d</i></div>", "<div><b>a[]</b><i>d</i></div>")]
    [InlineData("<ul><li>a[b</li><li>c</li><li>d]e</li><li>f</li></ul>", "<ul><li>a[]e</li><li>f</li></ul>")]
    [InlineData("<div>a[b</div><ul><li>c]d</li></ul>", "<div>a[]d</div>")]
    [InlineData("<p>a[b</p>c]<hr>d", "<p>a[]</p><hr>d")]
    [InlineData("<div>a[b</div><table><tbody><tr><td>c</td></tr></tbody></table><div>d]e</div>", "<div>a[]e</div>")]
    [InlineData("<div>a[b</div><table><tbody><tr><td>c</td><td>d]e</td></tr></tbody></table>", "<div>a[]</div><table><tbody><tr><td><br></td><td>e</td></tr></tbody></table>")]
    [InlineData("<table><tbody><tr><td>a[b</td><td>c</td></tr></tbody></table><div>d]e</div>", "<table><tbody><tr><td>a[]</td><td><br></td></tr></tbody></table><div>e</div>")]
    [InlineData("<table><tbody><tr><td>[a</td><td>b]</td></tr></tbody></table>", "<table><tbody><tr><td>[]<br></td><td><br></td></tr></tbody></table>")]
    [InlineData("<div>a</div>[<table><tbody><tr><td>c</td></tr></tbody></table>]<div>b</div>", "<div>a</div><div>[]b</div>")]
    [InlineData("<div>a[b<br>c<br>d]e</div>", "<div>a[]e</div>")]
    [InlineData("a[b<p>c]d</p>e", "a[]d<br>e")]
    // The lines around a paragraph stay apart.
    [InlineData("a<p>[b</p>]c", "a<br>[]c")]
    [InlineData("a[<p>b]</p>c", "a[]<br>c")]
    [InlineData("<b>a<p>[b</p>]c</b>", "<b>a<br>[]c</b>")]
    [InlineData("<i>a</i><p>[b</p>]<img src=\"x\">", "<i>a</i><br>[]<img src=\"x\">")]
    [InlineData("[a<p>b]</p>c", "[]<br>c")]
    [InlineData("<div>a [b] c</div>", "<div>a []&nbsp;c</div>")]
    [InlineData("<blockquote>a[b</blockquote><div>c]d</div>", "<blockquote>a[]d</blockquote>")]
    public void DeletesSelection(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.DeleteBackward);
    }

    // The new text has the look of the old one, but not the color and the line of a link that is
    // gone.
    [Theory]
    [InlineData("<div>a<b>[b]</b>c</div>", "<div>a<b>x[]</b>c</div>")]
    [InlineData("<div>a<a href=\"y\">[b]</a>c</div>", "<div>ax[]c</div>")]
    [InlineData("<div>a<a href=\"y\">[b</a>c]</div>", "<div>ax[]</div>")]
    [InlineData("<div>a<a href=\"y\">b[c]d</a></div>", "<div>a<a href=\"y\">bx[]d</a></div>")]
    [InlineData("<div>a<a href=\"y\"><b style=\"color: red\">[b]</b></a>c</div>", "<div>a<span style=\"color: rgb(255, 0, 0)\"><b>x[]</b></span>c</div>")]
    [InlineData("<div>a<sup><font size=\"3\">[b]</font></sup>c</div>", "<div>a<sup><span style=\"font-size: 16px\">x[]</span></sup>c</div>")]
    public void TextReplacesSelection(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.InsertText("x"));
    }
}
