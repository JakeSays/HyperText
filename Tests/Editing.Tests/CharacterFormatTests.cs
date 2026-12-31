using System.Drawing;
using HyperText.Dom;
using HyperText.Editing.Commands;
using Xunit;

namespace HyperText.Editing.Tests;

public sealed class CharacterFormatTests
{
    [Theory]
    [InlineData("<div>[ab]</div>", "<div><b>[ab]</b></div>")]
    [InlineData("<div>a[b]c</div>", "<div>a<b>[b]</b>c</div>")]
    [InlineData("<div><b>[ab]</b></div>", "<div>[ab]</div>")]
    [InlineData("<div><b>a[b]c</b></div>", "<div><b>a</b>[b]<b>c</b></div>")]
    [InlineData("<div>a[b<b>c]d</b></div>", "<div>a<b>[bc]d</b></div>")]
    [InlineData("<div><b>a</b>[b]<b>c</b></div>", "<div><b>a[b]c</b></div>")]
    [InlineData("<div><i>a[b</i>c]</div>", "<div><i>a<b>[b</b></i><b>c]</b></div>")]
    [InlineData("<div><i>[ab]</i></div>", "<div><b><i>[ab]</i></b></div>")]
    [InlineData("<div>[ab</div><p>cd]</p>", "<div><b>[ab</b></div><p><b>cd]</b></p>")]
    [InlineData("<h1>a[b]</h1>", "<h1>a<span style=\"font-weight: normal\">[b]</span></h1>")]
    [InlineData("<div><strong class=\"x\">[ab]</strong></div>", "<div><span class=\"x\">[ab]</span></div>")]
    [InlineData("<div><span style=\"font-weight: 700; color: red\">a[b]</span></div>", "<div><span style=\"color: red\"><b>a</b>[b]</span></div>")]
    [InlineData("<div><span style=\"font: bold 12px Ahem\">a[b]</span></div>", "<div><span style=\"font: bold 12px Ahem\">a<span style=\"font-weight: normal\">[b]</span></span></div>")]
    [InlineData("<ul><li>[a</li>\n<li>b]</li></ul>", "<ul><li><b>[a</b></li>\n<li><b>b]</b></li></ul>")]
    [InlineData("<div>a[ ]b</div>", "<div>a<b>[ ]</b>b</div>")]
    [InlineData("<div>[a<br>b]</div>", "<div><b>[a</b><br><b>b]</b></div>")]
    [InlineData("<div>[a<span style=\"font: 12px Ahem\">b</span>c]</div>", "<div><b>[a</b><span style=\"font: 12px Ahem\"><b>b</b></span><b>c]</b></div>")]
    [InlineData("<div style=\"font-weight: 300\">[a]</div>", "<div style=\"font-weight: 300\"><b style=\"font-weight: bold\">[a]</b></div>")]
    public void TogglesBold(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.ToggleBold);
    }

    [Theory]
    [InlineData("<div>a[b]c</div>", "<div>a<u>[b]</u>c</div>")]
    [InlineData("<div><u>a[b]c</u></div>", "<div><u>a</u>[b]<u>c</u></div>")]
    [InlineData("<div style=\"text-decoration: underline\">a[b]c</div>", "<div><u>a</u>[b]<u>c</u></div>")]
    [InlineData("<div><span style=\"text-decoration: underline line-through\">[ab]</span></div>", "<div><span style=\"text-decoration: line-through\">[ab]</span></div>")]
    [InlineData("<div><a href=\"x\">[ab]</a></div>", "<div><a href=\"x\" style=\"text-decoration: none\">[ab]</a></div>")]
    // The selection starts before the table and still does so afterward, because the whole cells
    // would be selected otherwise.
    [InlineData(
        "[<table><tbody><tr><td>a</td><td>b<u>c]d</u></td></tr></tbody></table>",
        "[<table><tbody><tr><td><u>a</u></td><td><u>bc]d</u></td></tr></tbody></table>")]
    public void TogglesUnderline(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.ToggleUnderline);
    }

    [Theory]
    [InlineData("<div>a[b]</div>", "<div>a<sup>[b]</sup></div>")]
    [InlineData("<div>a<sub>[b]</sub></div>", "<div>a<sup>[b]</sup></div>")]
    [InlineData("<div>a<sup>[b]</sup></div>", "<div>a[b]</div>")]
    // The end of the selection is in an element that becomes a part of the one before it.
    [InlineData(
        "[<table><tbody><tr><td>a</td><td>b<sup>c<i></i>]</sup></td></tr></tbody></table>",
        "[<table><tbody><tr><td><sup>a</sup></td><td><sup>bc]<i></i></sup></td></tr></tbody></table>")]
    public void TogglesSuperscript(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.ToggleSuperscript);
    }

    [Theory]
    [InlineData("<div>a[b]</div>", "<div>a<span style=\"color: #ff0000\">[b]</span></div>")]
    [InlineData("<div><font color=\"blue\" face=\"Ahem\">a[b]</font></div>", "<div><font face=\"Ahem\"><span style=\"color: rgb(0, 0, 255)\">a</span><span style=\"color: #ff0000\">[b]</span></font></div>")]
    [InlineData("<div style=\"color: red\">[a]b</div>", "<div style=\"color: red\">[a]b</div>")]
    [InlineData("<div><span style=\"color: blue\">[a]</span></div>", "<div><span style=\"color: #ff0000\">[a]</span></div>")]
    [InlineData("<div><a href=\"x\">[a]</a></div>", "<div><a href=\"x\"><span style=\"color: #ff0000\">[a]</span></a></div>")]
    [InlineData("<div><span style=\"color: #ff0000\">a</span>[b]</div>", "<div><span style=\"color: #ff0000\">a[b]</span></div>")]
    public void ChangesColor(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.SetTextColor(Color.Red));
    }

    [Theory]
    [InlineData("<div>a[b]</div>", "<div>a<span style=\"font-size: 12pt\">[b]</span></div>", 12.0)]
    [InlineData("<div style=\"font-size: 16px\">[b]</div>", "<div style=\"font-size: 16px\">[b]</div>", 12.0)]
    [InlineData("<div><big>[b]</big></div>", "<div><span style=\"font-size: 10pt\">[b]</span></div>", 10.0)]
    public void ChangesSize(string markup, string expected, double size)
    {
        // The size of the browser is 16 pixels, which are 12 points.
        using var message = new EditedMessage("<div style=\"font-size: 20px\">" + markup + "</div>");
        message.Check("<div style=\"font-size: 20px\">" + expected + "</div>", EditCommands.SetFontSize(size));
    }

    [Fact]
    public void ChangesFont()
    {
        EditedMessage.Check(
            "<div>a[b]</div>",
            "<div>a<span style=\"font-family: 'Courier New', monospace\">[b]</span></div>",
            EditCommands.SetFont("'Courier New', monospace"));
    }

    [Theory]
    [InlineData("<div>a[b]</div>", "<div>a<span style=\"background-color: #ffff00\">[b]</span></div>")]
    [InlineData("<div><mark>a[b]</mark></div>", "<div><mark>a[b]</mark></div>")]
    [InlineData("<div><b><i>[b]</i></b></div>", "<div><span style=\"background-color: #ffff00\"><b><i>[b]</i></b></span></div>")]
    public void ChangesHighlight(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.SetHighlight(Color.Yellow));
    }

    [Fact]
    public void RemovesHighlight()
    {
        EditedMessage.Check(
            "<div><mark>a[b]c</mark></div>",
            "<div><span style=\"background-color: rgb(255, 255, 0)\">a</span>[b]<span style=\"background-color: rgb(255, 255, 0)\">c</span></div>",
            EditCommands.SetHighlight(null));
    }

    [Theory]
    [InlineData("<div><b>a[<i>b</i>]</b></div>", "<div><b>a</b>[b]</div>")]
    // A link looks like any other link then.
    [InlineData("<div><a href=\"x\"><u><font color=\"red\" size=\"5\">[b]</font></u></a></div>", "<div><a href=\"x\">[b]</a></div>")]
    [InlineData("<div><a href=\"x\" style=\"color: red; text-decoration: none\">[b]</a></div>", "<div><a href=\"x\">[b]</a></div>")]
    [InlineData("<div><a href=\"x\">a<i>[b]</i></a></div>", "<div><a href=\"x\">a[b]</a></div>")]
    [InlineData("<h1>[a]</h1>", "<h1>[a]</h1>")]
    [InlineData("<div>[a<code>b</code>c]</div>", "<div>[abc]</div>")]
    [InlineData("<div><tt>a[b]c</tt></div>", "<div><tt>a</tt>[b]<tt>c</tt></div>")]
    public void ClearsFormat(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.ClearFormat);
    }

    // The weight of the other text stays, even if it is neither the normal nor the bold one.
    [Theory]
    [InlineData(
        "<div><span style=\"font-weight: 100\">a[b]c</span></div>",
        "<div><span style=\"font-weight: 100\">a</span><b>[b]</b><span style=\"font-weight: 100\">c</span></div>")]
    [InlineData("<div><span style=\"font-weight: 900\">a[b]</span></div>", "<div><span style=\"font-weight: 900\">a</span>[b]</div>")]
    [InlineData("<div><b>a[b]</b></div>", "<div><b>a</b>[b]</div>")]
    public void OtherTextKeepsWeight(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.ToggleBold);
    }

    [Fact]
    public void FormatAppliesToNextText()
    {
        EditedMessage.Check("<div>a[]b</div>", "<div>a<b>xy[]</b>b</div>", EditCommands.ToggleBold, EditCommands.InsertText("x"), EditCommands.InsertText("y"));
        EditedMessage.Check("<div><b>a[]b</b></div>", "<div><b>a</b>x[]<b>b</b></div>", EditCommands.ToggleBold, EditCommands.InsertText("x"));
        EditedMessage.Check("<div>[]<br></div>", "<div><b>x[]</b></div>", EditCommands.ToggleBold, EditCommands.InsertText("x"));
        EditedMessage.Check("<div>a[]</div>", "<div>ax[]</div>", EditCommands.ToggleBold, EditCommands.ToggleBold, EditCommands.InsertText("x"));
        EditedMessage.Check("<div>a[]</div>", "<div>a</div><div><b>x[]</b></div>", EditCommands.ToggleBold, EditCommands.InsertParagraph, EditCommands.InsertText("x"));
    }

    [Fact]
    public void MovingCaretForgetsFormat()
    {
        using var message = new EditedMessage("<div>a[]b</div>");
        var session = message.Editor.Session;
        var place = session.Start;
        message.Editor.Execute(EditCommands.ToggleBold);
        session.SetCaret(new DomPosition(place.Node, 0));
        message.Editor.EndTyping();
        session.SetCaret(place);
        message.Editor.EndTyping();
        message.Editor.Type("x");
        Assert.Equal("<div>ax[]b</div>", message.GetMarkup());
    }

    // The user can click at the caret, which leads to another position for the same place. The
    // number is that of the child in the block.
    [Theory]
    [InlineData("<div>a[]</div>", 1, "<div>a<b>x[]</b></div>")]
    [InlineData("<div>[]a</div>", 0, "<div><b>x[]</b>a</div>")]
    [InlineData("<div>[]<br></div>", 0, "<div><b>x[]</b></div>")]
    public void SamePlaceKeepsFormat(string markup, int child, string expected)
    {
        using var message = new EditedMessage(markup);
        message.Editor.Execute(EditCommands.ToggleBold);
        message.Editor.EndTyping();
        message.Editor.Session.SetCaret(new DomPosition(message.Body.FirstChild!, child));
        message.Editor.EndTyping();
        message.Editor.Type("x");
        Assert.Equal(expected, message.GetMarkup());
    }

    [Theory]
    [InlineData("<div>a<b>[b]</b>c</div>", "<div>a<b>x[]</b>c</div>")]
    [InlineData("<div><b>a[b</b>c]</div>", "<div><b>ax[]</b></div>")]
    [InlineData("<div>a<b>b[]</b></div>", "<div>a<b>x[]</b></div>")]
    public void NewTextLooksLikeDeletedText(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.DeleteBackward, EditCommands.InsertText("x"));
    }
}
