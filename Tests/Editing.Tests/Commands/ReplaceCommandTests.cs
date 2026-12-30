using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Layout.Positions;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Editing.Tests.Commands;

public sealed class ReplaceCommandTests
{
    // The old text is "a" everywhere.
    [Theory]
    [InlineData("<p>xay[]</p>", "b", "<p>xb[]y</p>")]
    [InlineData("<p>xay[]</p>", "", "<p>x[]y</p>")]
    [InlineData("<p>x<b>a</b>y[]</p>", "b", "<p>x<b>b[]</b>y</p>")]
    // A link keeps its address.
    [InlineData("<p><a href=\"x\">a</a>[]</p>", "b", "<p><a href=\"x\">b[]</a></p>")]
    [InlineData("<p>x a y[]</p>", "", "<p>x []&nbsp;y</p>")]
    [InlineData("<p>x a[]</p>", "b ", "<p>x b&nbsp;[]</p>")]
    [InlineData("<p>x a y[]</p>", "b c", "<p>x b c[] y</p>")]
    [InlineData("<p>x a y[]</p>", "b\r\nc", "<p>x b c[] y</p>")]
    [InlineData("<pre>x a y[]</pre>", " b", "<pre>x  b[] y</pre>")]
    [InlineData("<p>a[]</p>", "", "<p>[]<br></p>")]
    public void TextChanges(string markup, string text, string expected)
    {
        using var message = new EditedMessage(markup);
        message.Check(expected, new ReplaceCommand(FindAll(message, "a"), text, false));
    }

    [Theory]
    [InlineData("<p>a a<b>a</b></p><p>[x]a</p>", "bc", "<p>bc bc<b>bc</b></p><p>[x]bc</p>")]
    [InlineData("<p>aaa[]</p>", "aa", "<p>aaaaaa[]</p>")]
    [InlineData("<p>[aa]</p>", "", "<p>[]<br></p>")]
    [InlineData("<p>x[]</p><blockquote>a</blockquote>", "b", "<p>x[]</p><blockquote>b</blockquote>")]
    public void SelectionStays(string markup, string text, string expected)
    {
        using var message = new EditedMessage(markup);
        message.Check(expected, new ReplaceCommand(FindAll(message, "a"), text, true));
    }

    // A match can go through several elements.
    [Fact]
    public void MatchEndsInOtherElement()
    {
        using var message = new EditedMessage("<p>x<i>ab</i><b>cd</b>y[]</p>");
        var start = ((Element)message.Body.FirstChild!).ChildNodes[1]!.FirstChild!;
        var end = ((Element)message.Body.FirstChild!).ChildNodes[2]!.FirstChild!;
        var place = new PositionRange(new DomPosition(start, 1), new DomPosition(end, 1));
        message.Check("<p>x<i>a12[]</i><b>d</b>y</p>", new ReplaceCommand([place], "12", false));
    }

    [Fact]
    public void RandomReplacementsKeepRules()
    {
        const int Count = 1000;
        string[] texts = ["", "x", " x ", "x  y"];
        for (var seed = 0; seed < Count; seed++)
        {
            var random = new Random(seed);
            using var message = new EditedMessage(new RandomMarkup(random).Create() + "<p>[]z</p>");
            RandomEditor.SelectAnything(random, message.Document, message.Body);
            var letter = (char)('a' + random.Next(5));
            var before = message.Body.InnerHtml;
            if (!message.Editor.Execute(new ReplaceCommand(FindAll(message, letter.ToString()), texts[random.Next(texts.Length)], random.Next(2) == 0)))
            {
                continue;
            }

            message.CheckTree();
            Assert.DoesNotContain(letter, message.Body.TextContent!);
            message.Editor.Execute(EditCommands.Undo);
            Assert.Equal(before, message.Body.InnerHtml);
        }
    }

    private static List<PositionRange> FindAll(EditedMessage message, string searchedText)
    {
        var places = new List<PositionRange>();
        foreach (var node in message.Body.Descendants)
        {
            if (node is not Text text)
            {
                continue;
            }

            for (var i = text.Data.IndexOf(searchedText, StringComparison.Ordinal); i >= 0; i = text.Data.IndexOf(searchedText, i + 1, StringComparison.Ordinal))
            {
                places.Add(new PositionRange(new DomPosition(text, i), new DomPosition(text, i + searchedText.Length)));
            }
        }

        return places;
    }
}
