using HyperText.Editing.Commands;
using Xunit;

namespace HyperText.Editing.Tests;

public sealed class TypingTests
{
    // All lines of a document have an element, and the parts of a list or a table do not need one.
    [Theory]
    [InlineData("<hr>[]<div>a</div>", "x", "<hr><div>x[]</div><div>a</div>")]
    [InlineData("<div>a</div>[]<hr>", "x", "<div>a</div><div>x[]</div><hr>")]
    [InlineData("<hr>[]", " ", "<hr><div>&nbsp;[]<br></div>")]
    [InlineData("<blockquote><hr>[]</blockquote>", "x", "<blockquote><hr><div>x[]</div></blockquote>")]
    [InlineData("<ul><li><hr>[]</li></ul>", "x", "<ul><li><hr>x[]</li></ul>")]
    public void TextBesideLineGetsElement(string markup, string text, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.InsertText(text));
    }

    // A space between two blocks is not visible, so nothing can change before it.
    [Theory]
    [InlineData("<hr>[]<div>a</div>")]
    [InlineData("<ul><li><hr>[]</li></ul>")]
    [InlineData("<div><hr>[]<p>a</p></div>")]
    public void SpaceBesideLineIsPossible(string markup)
    {
        using var message = new EditedMessage(markup);
        message.Editor.Type(" ");
        message.Editor.Type(" ");
        message.CheckTree();
    }

    [Theory]
    [InlineData("<div>a[]b</div>", "<div>ax[]b</div>")]
    [InlineData("<div>[]b</div>", "<div>x[]b</div>")]
    [InlineData("<div><b>a[]</b>b</div>", "<div><b>ax[]</b>b</div>")]
    [InlineData("<div><b>a</b>[]b</div>", "<div><b>ax[]</b>b</div>")]
    [InlineData("<div>[]<br></div>", "<div>x[]</div>")]
    [InlineData("<div><b>[]<br></b></div>", "<div><b>x[]</b></div>")]
    [InlineData("[]", "<div>x[]</div>")]
    [InlineData("a[]", "ax[]")]
    [InlineData("<div>a<br>[]<br>b</div>", "<div>a<br>x[]<br>b</div>")]
    [InlineData("<div>a<br>[]</div>", "<div>ax[]</div>")]
    [InlineData("<div>a[b]c</div>", "<div>ax[]c</div>")]
    [InlineData("<div>a<img>[]</div>", "<div>a<img>x[]</div>")]
    [InlineData("<div>[]<img></div>", "<div>x[]<img></div>")]
    [InlineData("<table><tbody><tr><td>[]</td></tr></tbody></table>", "<table><tbody><tr><td>x[]</td></tr></tbody></table>")]
    [InlineData("<ul><li>[]</li></ul>", "<ul><li>x[]</li></ul>")]
    public void InsertsText(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.InsertText("x"));
    }

    [Theory]
    [InlineData("<div><a href=\"y\">a[]</a></div>", "<div><a href=\"y\">a</a>x[]</div>")]
    [InlineData("<div><a href=\"y\">[]a</a></div>", "<div>x[]<a href=\"y\">a</a></div>")]
    [InlineData("<div><a href=\"y\">a[]b</a></div>", "<div><a href=\"y\">ax[]b</a></div>")]
    [InlineData("<div><a href=\"y\"><b>a[]</b></a>c</div>", "<div><a href=\"y\"><b>a</b></a>x[]c</div>")]
    public void TextBesideLinkDoesNotBelongToIt(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.InsertText("x"));
    }

    [Theory]
    [InlineData("<div>a[]</div>", "<div>a&nbsp;[]</div>")]
    [InlineData("<div>[]a</div>", "<div>&nbsp;[]a</div>")]
    [InlineData("<div>a[]b</div>", "<div>a []b</div>")]
    [InlineData("<div>a[] b</div>", "<div>a []&nbsp;b</div>")]
    [InlineData("<div>a&nbsp;[]</div>", "<div>a &nbsp;[]</div>")]
    [InlineData("<div>a <b>[]b</b></div>", "<div>a &nbsp;[]<b>b</b></div>")]
    [InlineData("<div style=\"white-space: pre-wrap\">a []</div>", "<div style=\"white-space: pre-wrap\">a  []</div>")]
    public void KeepsSpacesVisible(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.InsertText(" "));
    }

    [Theory]
    [InlineData("<div>a&nbsp;[]</div>", "<div>a x[]</div>")]
    [InlineData("<div>10&nbsp;kg a&nbsp;[]</div>", "<div>10&nbsp;kg a x[]</div>")]
    [InlineData("<div>\n  a\n  b[]  c\n</div>", "<div>a bx[] c</div>")]
    [InlineData("<div>a \n<b> b[]</b></div>", "<div>a <b>bx[]</b></div>")]
    public void RemovesInvisibleSpaces(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.InsertText("x"));
    }

    [Fact]
    public void LineBreaksStartParagraphs()
    {
        EditedMessage.Check("<div>a[]b</div>", "<div>ax</div><div><br></div><div>y[]b</div>", EditCommands.InsertText("x\r\n\ny"));
    }

    [Fact]
    public void TypingIsOneStep()
    {
        using var message = new EditedMessage("<div>[]<br></div>");
        message.Editor.Type("a");
        message.Editor.Type("b");
        message.Editor.Type(" ");
        message.Editor.EndTyping();
        message.Editor.Type("c");
        Assert.Equal("<div>ab c[]</div>", message.GetMarkup());

        message.Editor.History.Undo();
        Assert.Equal("<div>ab&nbsp;[]</div>", message.GetMarkup());

        message.Editor.History.Undo();
        Assert.Equal("<div>[]<br></div>", message.GetMarkup());
        Assert.False(message.Editor.History.CanUndo);
        Assert.False(message.Editor.History.IsModified);
    }
}
