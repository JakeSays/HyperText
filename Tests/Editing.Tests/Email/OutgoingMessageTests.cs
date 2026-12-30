using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Email;
using HyperText.Editing.Images;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Editing.Tests.Email;

public sealed class OutgoingMessageTests
{
    private const string QuoteStart = "<blockquote type=\"cite\">";

    [Theory]
    [InlineData("<div>a</div><div>b</div>", "a\nb\n")]
    [InlineData("<div>a<br>b</div><div><br></div><div>c</div>", "a\nb\n\nc\n")]
    [InlineData("<div>a  b&nbsp; c\n d</div>", "a b  c d\n")]
    [InlineData("<div><br></div>", "")]
    [InlineData("<pre>a\n  b</pre>", "a\n  b\n")]
    [InlineData("<div>a<hr>b</div>", "a\n----------------------------------------\nb\n")]
    // Paragraphs with margins have an empty line between them.
    [InlineData("<p>a</p><p>b</p>", "a\n\nb\n")]
    [InlineData("<h1>a</h1><div>b</div>", "a\n\nb\n")]
    [InlineData("<p style=\"margin: 0\">a</p><p style=\"margin: 0\">b</p>", "a\nb\n")]
    [InlineData("<p>a</p><div><br></div><p>b</p>", "a\n\n\nb\n")]
    public void LinesAreLikeOnTheScreen(string markup, string expected)
    {
        Assert.Equal(expected, CreateMessage(markup).PlainText);
    }

    [Theory]
    [InlineData("<ul><li>a<li>b</ul>", "- a\n- b\n")]
    [InlineData("<ol start=\"9\"><li>a<li>b<br>c</ol>", "9. a\n10. b\n    c\n")]
    [InlineData("<ol type=\"a\"><li>a<li>b</ol>", "a. a\nb. b\n")]
    [InlineData("<ol><li>a<ul><li>b</ul><li value=\"5\">c</ol>", "1. a\n   - b\n5. c\n")]
    [InlineData("<ol><li><p>a</p><p>b</p></ol>", "1. a\n\n   b\n")]
    [InlineData("<ul style=\"list-style: none\"><li>a</ul>", "a\n")]
    public void ListsHaveMarkers(string markup, string expected)
    {
        Assert.Equal(expected, CreateMessage(markup).PlainText);
    }

    [Theory]
    [InlineData("a" + QuoteStart + "b<br><br>c</blockquote>", "a\n> b\n>\n> c\n")]
    [InlineData(QuoteStart + "a" + QuoteStart + "b</blockquote></blockquote>", "> a\n>> b\n")]
    [InlineData(QuoteStart + "<ul><li>a</ul></blockquote>", "> - a\n")]
    // This element only moves the text to the right.
    [InlineData("<blockquote style=\"border: none; margin: 0 0 0 40px\">a</blockquote>", "a\n")]
    public void QuotesHaveSigns(string markup, string expected)
    {
        Assert.Equal(expected, CreateMessage(markup, "blockquote { margin: 0 }").PlainText);
    }

    [Theory]
    [InlineData("<a href=\"https://a.example/b\">c</a> d", "c <https://a.example/b> d\n")]
    [InlineData("<a href=\"https://a.example/\">a.example</a>", "a.example\n")]
    [InlineData("<a href=\"https://a.example/b\">https://a.example/b</a>", "https://a.example/b\n")]
    [InlineData("<a href=\"mailto:b@a.example\">b@a.example</a>", "b@a.example\n")]
    [InlineData("<a href=\"mailto:b@a.example\">c <b>d</b></a>", "c d <mailto:b@a.example>\n")]
    [InlineData("<a href=\"#b\">c</a>", "c\n")]
    [InlineData("<a href=\"https://a.example/b\"><img src=\"c.png\" alt=\"d\"></a>", "[d] <https://a.example/b>\n")]
    [InlineData("a <img src=\"c.png\" alt=\"\"> b", "a  b\n")]
    public void LinksHaveTheirAddress(string markup, string expected)
    {
        Assert.Equal(expected, CreateMessage(markup).PlainText);
    }

    [Theory]
    [InlineData("<table><tr><td>a<td>b<tr><td>c<td></table>", "a\tb\nc\n")]
    [InlineData("<table><tr><td>a<br>b<td>c</table>", "a\nb\nc\n")]
    [InlineData("<table><tr><td><table><tr><td>a<td>b</table><td>c</table>", "a\tb\nc\n")]
    public void CellsAreBesideEachOther(string markup, string expected)
    {
        Assert.Equal(expected, CreateMessage(markup).PlainText);
    }

    [Fact]
    public void HtmlIsWholeDocument()
    {
        Assert.StartsWith("<!DOCTYPE html><html><head>", CreateMessage("<p>a</p>").Html);
        Assert.EndsWith("<body><p>a</p></body></html>", CreateMessage("<p>a</p>").Html);
    }

    [Fact]
    public void PicturesAreListedIfTheyAreUsed()
    {
        var type = ImageFileType.Find("GIF8"u8)!;
        var first = EmbeddedImage.Create("GIF8"u8.ToArray(), type, 1);
        var second = EmbeddedImage.Create("GIF8"u8.ToArray(), type, 2, "name.gif");
        const string Others = "<img src=\"cid:logo%25@a.example\"><p style=\"background: url(cid:b@a.example)\">a</p><img src=\"https://a.example/c.png\">";
        var message = CreateMessage($"<img src=\"cid:{second.ContentId}\">{Others}", "", first, second);
        Assert.Equal([second], message.EmbeddedImages);
        Assert.Equal("name.gif", second.FileName);
        Assert.Equal(["logo%@a.example", "b@a.example"], message.ReferencedContentIds);
    }

    // A quote with its original CSS can contain them.
    [Fact]
    public void HiddenTextIsOnlyInHtml()
    {
        using var message = new EditedMessage("<p>a[]</p><p>b <i>c</i> <img src=\"d\" alt=\"e\"></p><div>f</div>");
        var hiddenNodes = new HashSet<Node>();
        foreach (var node in message.Body.Descendants)
        {
            if (node is ImageElement or Text { Data: "c" or "f" })
            {
                hiddenNodes.Add(node);
            }
        }

        var result = OutgoingMessage.Create(message.Editor, [], hiddenNodes);
        Assert.Equal("a\n\nb\n", result.PlainText);
        Assert.Contains("<i>c</i>", result.Html);
        Assert.True(result.HasHiddenContent);
        Assert.False(OutgoingMessage.Create(message.Editor, [], []).HasHiddenContent);
    }

    // The user can delete a quote, and its rules are useless then.
    [Theory]
    [InlineData("<div class=\"htmlcontrol-original-1\">a</div>", true, false)]
    [InlineData("<div class=\"b htmlcontrol-original-12\">a</div>", false, true)]
    [InlineData("<div>a</div>", false, false)]
    public void OnlyUsedStyleSheetsRemain(string markup, bool hasFirst, bool hasSecond)
    {
        using var message = new EditedMessage("[]" + markup);
        const string First = "<style class=\"htmlcontrol-sheet\">.htmlcontrol-original-1 p { background: url(cid:first) }</style>";
        const string Second = "<style class=\"htmlcontrol-sheet\">.htmlcontrol-original-12 p { background: url(cid:second) }</style>";
        message.Document.Head!.InnerHtml = First + Second;
        var result = OutgoingMessage.Create(message.Editor, [], []);
        Assert.Equal(hasFirst, result.Html.Contains(First));
        Assert.Equal(hasSecond, result.Html.Contains(Second));
        Assert.Equal(hasFirst, result.ReferencedContentIds.Contains("first"));
        Assert.Equal(hasSecond, result.ReferencedContentIds.Contains("second"));
    }

    // A draft can be saved while the user chooses characters in an input method.
    [Fact]
    public void UnconfirmedTextIsLeftOut()
    {
        using var message = new EditedMessage("<p>a[]b</p>");
        message.Editor.SetComposition("xy");
        var result = OutgoingMessage.Create(message.Editor, [], []);
        Assert.Equal("ab\n", result.PlainText);
        Assert.EndsWith("<body><p>ab</p></body></html>", result.Html);
        Assert.Equal("<p>axy[]b</p>", message.GetMarkup());
        Assert.True(message.Editor.HasComposition);
        Assert.False(message.Editor.History.CanUndo);
    }

    private static OutgoingMessage CreateMessage(string markup, string styleSheet = "", params ReadOnlySpan<EmbeddedImage> images)
    {
        using var message = new EditedMessage("[]" + markup, styleSheet);
        return OutgoingMessage.Create(message.Editor, images, []);
    }
}
