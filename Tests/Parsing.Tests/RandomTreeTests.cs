using System;
using System.Threading;
using HyperText.Dom;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class RandomTreeTests
{
    private const int DocumentCount = 10_000;
    private const int MaximumPieceCount = 60;

    // The number of different pieces in one document. With few of them, the same rules meet more
    // often.
    private const int MaximumChoiceCount = 14;

    private static readonly string[] Pieces =
    [
        "<a>", "</a>", "<b>", "</b>", "<b id=x>", "<i>", "</i>", "<font size=1>", "</font>", "<nobr>", "</nobr>", "<p>", "</p>", "<div>", "</div>", "<br>", "</br>",
        "<table>", "</table>", "<tbody>", "</tbody>", "<tr>", "</tr>", "<td>", "</td>", "<caption>", "</caption>", "<colgroup>", "</colgroup>", "<col>",
        "<ul>", "</ul>", "<li>", "</li>", "<dd>", "<dt>", "<h1>", "</h2>", "<pre>\n", "<button>", "</button>", "<form>", "</form>", "<input type=hidden>",
        "<select>", "</select>", "<option>", "<option selected>", "<selectedcontent>", "</selectedcontent>", "<textarea>", "</textarea>", "<title>", "</title>", "<style>", "</style>",
        "<html c=d>", "</html>", "<head>", "</head>", "<body e=f>", "</body>", "<frameset>", "</frameset>", "<noscript>", "</noscript>", "<template>", "</template>",
        "<template shadowrootmode=open>", "<template shadowrootmode=closed shadowrootclonable>", "<template for=x>", "<?marker name=\"x\">", "<?start name=\"x\">", "<?end>",
        "<object>", "</object>", "<ruby>", "<rt>", "<svg>", "</svg>", "<foreignObject>", "</foreignObject>", "<desc>", "<math>", "</math>", "<mi>", "<annotation-xml encoding=text/html>",
        "<o:p>", "</o:p>", "<!--c-->", "<!DOCTYPE html>", "<?p i>", "<![CDATA[d]]>", "x", " ", "\n", "\0", "&nbsp;",
    ];

    private static readonly HtmlTag[] ContextTags =
    [
        HtmlTag.Div, HtmlTag.Body, HtmlTag.Html, HtmlTag.Head, HtmlTag.Table, HtmlTag.Tbody, HtmlTag.Tr, HtmlTag.Td, HtmlTag.Colgroup, HtmlTag.Caption,
        HtmlTag.Select, HtmlTag.Template, HtmlTag.Frameset, HtmlTag.Title, HtmlTag.Form,
    ];

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void EveryDocumentIsAValidTree(int seed)
    {
        var random = new Random(seed);
        var parser = new HtmlParser(new HtmlParserOptions());
        for (var i = 0; i < DocumentCount; i++)
        {
            var markup = CreateMarkup(random);
            var result = parser.ParseDocument(markup, CancellationToken.None);
            Assert.Equal(HtmlParseOutcome.Complete, result.Outcome);
            CheckDocument(result.Document);
        }
    }

    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    public void EveryFragmentIsAValidTree(int seed)
    {
        var random = new Random(seed);
        var parser = new HtmlParser(new HtmlParserOptions());
        for (var i = 0; i < DocumentCount; i++)
        {
            var markup = CreateMarkup(random);
            var tag = ContextTags[random.Next(ContextTags.Length)];
            var context = new Document().CreateElement(tag);
            var result = parser.ParseFragment(markup, context, CancellationToken.None);
            Assert.Equal(HtmlParseOutcome.Complete, result.Outcome);
            TreeCheck.Run(result.Fragment);
        }
    }

    // Parsing can stop after any token, in every state of the tree builder.
    [Theory]
    [InlineData(7)]
    [InlineData(8)]
    public void EveryIncompleteDocumentIsAValidTree(int seed)
    {
        var random = new Random(seed);
        for (var i = 0; i < DocumentCount; i++)
        {
            var maximumNodeCount = random.Next(1, MaximumPieceCount);
            var maximumOpenElementCount = random.Next(1, MaximumPieceCount);
            var parser = new HtmlParser(new HtmlParserOptions(maximumNodeCount, maximumOpenElementCount));
            var result = parser.ParseDocument(CreateMarkup(random), CancellationToken.None);
            CheckDocument(result.Document);
        }
    }

    private static string CreateMarkup(Random random)
    {
        var choices = random.GetItems(Pieces, random.Next(1, MaximumChoiceCount));
        return string.Concat(random.GetItems(choices, random.Next(MaximumPieceCount)));
    }

    private static void CheckDocument(Document document)
    {
        TreeCheck.Run(document);
        Assert.Equal(HtmlTag.Html, document.DocumentElement?.Tag);
        Assert.NotNull(document.Head);
        Assert.NotNull(document.Body);
    }
}
