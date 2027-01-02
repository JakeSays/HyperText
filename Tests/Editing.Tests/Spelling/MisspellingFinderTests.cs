using System.Collections.Generic;
using System.Linq;
using System.Text;
using HyperText.Editing.Commands;
using HyperText.Editing.Spelling;
using Xunit;

namespace HyperText.Editing.Tests.Spelling;

public sealed class MisspellingFinderTests
{
    [Theory]
    [InlineData("<p>good bad</p><p>worse</p>", "bad|worse")]
    [InlineData("<p>go<b>od</b> ba<i>d</i></p>", "bad")]
    [InlineData("bad<br>good<div>worse</div>bad", "bad|worse|bad")]
    [InlineData("<table><tbody><tr><td>bad</td><td>good</td></tr></tbody></table>", "bad")]
    // The user did not write these parts, or they are not normal text.
    [InlineData("<blockquote type=\"cite\">bad</blockquote><p>worse</p>", "worse")]
    [InlineData("<div class=\"htmlcontrol-quote\">bad</div><p>worse</p>", "worse")]
    [InlineData("<div class=\"htmlcontrol-signature\">bad</div><p>worse</p>", "worse")]
    [InlineData("<pre>bad</pre><p>worse</p>", "worse")]
    [InlineData("<p><code>bad</code> <span spellcheck=\"false\">bad</span> worse</p>", "worse")]
    [InlineData("<p><span style=\"display: none\">bad</span> worse</p>", "worse")]
    [InlineData("<p><img alt=\"bad\"> <!--bad--> worse</p>", "worse")]
    public void FindsWordsOfUser(string markup, string expected)
    {
        using var message = new EditedMessage(markup + "[]");
        Assert.Equal(expected, string.Join('|', Find(message).Select(misspelling => misspelling.Word)));
    }

    // Outside email, the user has written the quotes.
    [Fact]
    public void QuotesCanBeText()
    {
        using var message = new EditedMessage("<blockquote>bad <i>worse</i></blockquote><p>good[]</p>");
        Assert.Empty(Find(message));
        message.Options.CheckQuotes = true;
        Assert.Equal(["bad", "worse"], Find(message).Select(misspelling => misspelling.Word));
    }

    [Fact]
    public void PositionsAreExact()
    {
        using var message = new EditedMessage("<p>good\n  ba<b>d</b> good[]</p>");
        var misspelling = Assert.Single(Find(message));
        message.Document.Selection.SetBaseAndExtent(misspelling.Start.Node, misspelling.Start.Offset, misspelling.End.Node, misspelling.End.Offset);
        Assert.Equal("<p>good\n  [ba<b>d]</b> good</p>", message.GetMarkup());
        Assert.True(misspelling.Touches(misspelling.Start));
        Assert.True(misspelling.Touches(misspelling.End));
        Assert.False(misspelling.Touches(new(misspelling.Start.Node, misspelling.Start.Offset - 1)));

        // A replacement has the look of the old word.
        message.Editor.Execute(EditCommands.InsertText("good"));
        Assert.Equal("<p>good good[] good</p>", message.GetMarkup());
    }

    private static List<Misspelling> Find(EditedMessage message)
    {
        var dictionary = SpellingDictionary.Parse(Encoding.UTF8.GetBytes("SET UTF-8\n"), Encoding.UTF8.GetBytes("1\ngood\n"));
        return new MisspellingFinder(message.Editor.Session, new SpellChecker([dictionary], null)).Find(MessageTexts.FindAll(message));
    }
}
