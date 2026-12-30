using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Editing.Tests.Commands;

public sealed class MoveSelectionTests
{
    // The target is the start of the text in the element with the identifier "t", plus an offset.
    [Theory]
    [InlineData("<p>a [b] c</p><p id=\"t\">de</p>", 1, "b", "<p>a &nbsp;c</p><p id=\"t\">db[]e</p>")]
    [InlineData("<p id=\"t\">de</p><p>a[b]c</p>", 2, "b", "<p id=\"t\">deb[]</p><p>ac</p>")]
    [InlineData("<p id=\"t\">ab[c]</p>", 0, "c", "<p id=\"t\">c[]ab</p>")]
    [InlineData("<p>[a]</p><p id=\"t\">b</p>", 1, "<b>a</b>", "<p><br></p><p id=\"t\">b<b>a[]</b></p>")]
    [InlineData("<p>a[b</p><p>c]d</p><p id=\"t\">ef</p>", 1, "<p>b</p><p>c</p>", "<p>ad</p><p id=\"t\">eb</p><p>c[]f</p>")]
    [InlineData("<ul><li>[a]</li><li>b</li></ul><p id=\"t\">c</p>", 0, "a", "<ul><li><br></li><li>b</li></ul><p id=\"t\">a[]c</p>")]
    [InlineData("<p>[<img src=\"x\">]</p><p id=\"t\">bc</p>", 1, "<img src=\"x\">", "<p><br></p><p id=\"t\">b<img src=\"x\">[]c</p>")]
    public void ContentMoves(string markup, int offset, string content, string expected)
    {
        using var message = new EditedMessage(markup);
        message.Check(expected, new MoveSelectionCommand(content, FindTarget(message, offset)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ContentCannotMoveIntoItself(int offset)
    {
        using var message = new EditedMessage("<p id=\"t\">a[bc]d</p>");
        Assert.False(message.Editor.CanExecute(new MoveSelectionCommand("bc", FindTarget(message, offset))));
    }

    [Fact]
    public void RandomMovementsKeepRules()
    {
        const int Count = 1500;
        var moveCount = 0;
        for (var seed = 0; seed < Count; seed++)
        {
            var random = new Random(seed);
            using var message = new EditedMessage(new RandomMarkup(random).Create() + "<p>[]xyz</p>");
            var positions = new List<DomPosition>();
            foreach (var node in message.Body.Descendants)
            {
                if (node is Text { Parent: not (TableElement or TableSectionElement or TableRowElement or OrderedListElement or UnorderedListElement) } text)
                {
                    positions.Add(new DomPosition(text, random.Next(text.Length + 1)));
                }
            }

            RandomEditor.SelectAnything(random, message.Document, message.Body);
            var before = message.Body.InnerHtml;
            var content = random.Next(2) == 0
                ? "<b>1</b>2"
                : "<p>1</p><p>2</p>";
            var command = new MoveSelectionCommand(content, positions[random.Next(positions.Count)]);
            if (!message.Editor.Execute(command))
            {
                continue;
            }

            moveCount++;
            message.CheckTree();
            Assert.Contains("1", message.Body.TextContent);
            message.Editor.Execute(EditCommands.Undo);
            Assert.Equal(before, message.Body.InnerHtml);
        }

        Assert.True(moveCount > Count / 10, $"Only {moveCount} movements were possible.");
    }

    private static DomPosition FindTarget(EditedMessage message, int offset)
    {
        var element = message.Document.FindElementById("t")!;
        var remaining = offset;
        foreach (var node in element.Descendants)
        {
            if (node is not Text text)
            {
                continue;
            }

            if (remaining <= text.Length)
            {
                return new DomPosition(text, remaining);
            }

            remaining -= text.Length;
        }

        throw new ArgumentOutOfRangeException(nameof(offset), offset, "The element is too short.");
    }
}
