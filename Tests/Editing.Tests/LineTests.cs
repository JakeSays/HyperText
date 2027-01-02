using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.Paragraphs;
using Xunit;

namespace HyperText.Editing.Tests;

public sealed class LineTests
{
    [Theory]
    [InlineData("<div>a[]b</div>", "<div>a</div><div>[]b</div>")]
    [InlineData("<div>ab[]</div>", "<div>ab</div><div>[]<br></div>")]
    [InlineData("<div>[]ab</div>", "<div><br></div><div>[]ab</div>")]
    [InlineData("<div>[]<br></div>", "<div><br></div><div>[]<br></div>")]
    [InlineData("<p style=\"margin:0\">a[]b</p>", "<p style=\"margin:0\">a</p><p style=\"margin:0\">[]b</p>")]
    [InlineData("<div id=\"x\">a[]b</div>", "<div id=\"x\">a</div><div>[]b</div>")]
    [InlineData("<div>a <b>b[] c</b></div>", "<div>a <b>b</b></div><div><b>[]&nbsp;c</b></div>")]
    [InlineData("<div><b>ab[]</b></div>", "<div><b>ab</b></div><div><b>[]<br></b></div>")]
    [InlineData("<div><b>[]ab</b></div>", "<div><b><br></b></div><div><b>[]ab</b></div>")]
    [InlineData("<div><a href=\"x\">ab[]</a></div>", "<div><a href=\"x\">ab</a></div><div>[]<br></div>")]
    [InlineData("<div>a<br>b[]c<br>d</div>", "<div>a<br>b</div><div>[]c<br>d</div>")]
    [InlineData("<div>a<br>b[]<br>d</div>", "<div>a<br>b</div><div>[]<br>d</div>")]
    [InlineData("<div>a[b]c</div>", "<div>a</div><div>[]c</div>")]
    [InlineData("<ul><li>a[]b</li></ul>", "<ul><li>a</li><li>[]b</li></ul>")]
    [InlineData("<ul><li>a[]<ul><li>b</li></ul></li></ul>", "<ul><li>a</li><li>[]<br><ul><li>b</li></ul></li></ul>")]
    [InlineData("<h1>a[]b</h1>", "<h1>a</h1><h1>[]b</h1>")]
    [InlineData("<h1>ab[]</h1>", "<h1>ab</h1><div>[]<br></div>")]
    [InlineData("<h1>ab[]<br></h1>", "<h1>ab</h1><div>[]<br></div>")]
    [InlineData("<h1>[]<br></h1>", "<h1><br></h1><div>[]<br></div>")]
    [InlineData("<h1>[ab]</h1><p>c</p>", "<h1><br></h1><div>[]<br></div><p>c</p>")]
    [InlineData("<h1><i>[]ab</i></h1>", "<h1><i><br></i></h1><h1><i>[]ab</i></h1>")]
    public void SplitsBlock(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.InsertParagraph);
    }

    [Theory]
    [InlineData("a[]b", "a<div>[]b</div>")]
    [InlineData("ab[]", "ab<div>[]<br></div>")]
    [InlineData("[]ab", "<div><br></div>[]ab")]
    [InlineData("a[]b<br>c", "a<div>[]b</div>c")]
    [InlineData("ab[]<br>c", "ab<div>[]<br></div>c")]
    [InlineData("a<br>[]<br>c", "a<br><br><div>[]<br></div>c")]
    [InlineData("a[]b<div>c</div>", "a<div>[]b</div><div>c</div>")]
    [InlineData("a<table><tbody><tr><td>[]</td></tr></tbody></table>", "a<table><tbody><tr><td><br><div>[]<br></div></td></tr></tbody></table>")]
    [InlineData("<table><tbody><tr><td>a[]b</td></tr></tbody></table>", "<table><tbody><tr><td>a<div>[]b</div></td></tr></tbody></table>")]
    // At the start of the first table, there is a new line before the table, unless something was
    // selected.
    [InlineData("<table><tbody><tr><td>[]a</td></tr></tbody></table>", "<div>[]<br></div><table><tbody><tr><td>a</td></tr></tbody></table>")]
    [InlineData("<table><tbody><tr><td>[a]</td></tr></tbody></table>", "<table><tbody><tr><td><br><div>[]<br></div></td></tr></tbody></table>")]
    [InlineData("<div><div>a</div>b[]c</div>", "<div><div>a</div>b<div>[]c</div></div>")]
    [InlineData("<div class=\"htmlcontrol-signature\">a[]b</div>", "<div class=\"htmlcontrol-signature\">a<div>[]b</div></div>")]
    public void AddsBlock(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.InsertParagraph);
    }

    // An application can choose the element for new lines.
    [Theory]
    [InlineData("a[]b", "a<p>[]b</p>")]
    [InlineData("<hr>[]<br><hr>", "<hr><br><p>[]<br></p><hr>")]
    [InlineData("<h1>ab[]</h1>", "<h1>ab</h1><p>[]<br></p>")]
    [InlineData("<ul><li>[]<br></li></ul>", "<p>[]<br></p>")]
    public void NewLineHasChosenElement(string markup, string expected)
    {
        using var message = new EditedMessage(markup);
        message.Options.LineTag = HtmlTag.P;
        message.Check(expected, EditCommands.InsertParagraph);
    }

    [Theory]
    [InlineData("<h1>a[]b</h1>", "<p>a[]b</p>")]
    [InlineData("<pre>a[]b</pre>", "<p>a[]b</p>")]
    [InlineData("<ul><li><h1>a[]b</h1></li></ul>", "<ul><li>a[]b</li></ul>")]
    public void NormalTextHasChosenElement(string markup, string expected)
    {
        using var message = new EditedMessage(markup);
        message.Options.LineTag = HtmlTag.P;
        message.Check(expected, EditCommands.SetParagraphStyle(ParagraphStyle.Normal));
    }

    [Theory]
    [InlineData("<div>a[]b</div>", "<div>a<br>[]b</div>")]
    [InlineData("<div>ab[]</div>", "<div>ab<br>[]<br></div>")]
    [InlineData("<div>[]ab</div>", "<div><br>[]ab</div>")]
    [InlineData("<div><b>a[]</b>b</div>", "<div><b>a<br></b>[]b</div>")]
    [InlineData("<div>a []b</div>", "<div>a&nbsp;<br>[]b</div>")]
    [InlineData("<div>a[] b</div>", "<div>a<br>[]&nbsp;b</div>")]
    [InlineData("<pre>a[]b</pre>", "<pre>a<br>[]b</pre>")]
    [InlineData("<pre>ab[]</pre>", "<pre>ab<br>[]<br></pre>")]
    public void InsertsLineBreak(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.InsertLineBreak);
    }
}
