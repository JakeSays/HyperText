using System;
using System.Linq;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class HtmlParserTests
{
    private const string EmptyDocument = "| <html>\n|   <head>\n|   <body>";
    private const int LargeCount = 100_000;

    // The root counts as the first level.
    private const int MaximumDepth = 513;

    private readonly HtmlParser _parser = new(new HtmlParserOptions());
    private readonly HtmlParser _unlimitedParser = new(new HtmlParserOptions(int.MaxValue, int.MaxValue));

    [Theory]
    [InlineData("")]
    [InlineData(" \n")]
    [InlineData("</p")]
    [InlineData("<html>")]
    [InlineData("</head>")]
    public void MissingPartsOfADocumentAreAdded(string markup)
    {
        var result = _parser.ParseDocument(markup, CancellationToken.None);
        Assert.Equal(HtmlParseOutcome.Complete, result.Outcome);
        Assert.Equal(EmptyDocument, TreeLog.Describe(result.Document));
    }

    [Theory]
    [InlineData("<!DOCTYPE html>", DocumentMode.NoQuirks)]
    [InlineData("<!DOCTYPE HTML PUBLIC \"-//W3C//DTD HTML 4.01//EN\" \"http://www.w3.org/TR/html4/strict.dtd\">", DocumentMode.NoQuirks)]
    [InlineData("<!DOCTYPE html PUBLIC \"-//W3C//DTD XHTML 1.0 Transitional//EN\" \"http://www.w3.org/TR/xhtml1/DTD/xhtml1-transitional.dtd\">", DocumentMode.LimitedQuirks)]
    [InlineData("<!DOCTYPE HTML PUBLIC \"-//W3C//DTD HTML 4.01 Transitional//EN\" \"http://www.w3.org/TR/html4/loose.dtd\">", DocumentMode.LimitedQuirks)]
    [InlineData("<!DOCTYPE HTML PUBLIC \"-//W3C//DTD HTML 4.01 Transitional//EN\">", DocumentMode.Quirks)]
    [InlineData("<!DOCTYPE HTML PUBLIC \"-//w3c//dtd html 3.2//en\">", DocumentMode.Quirks)]
    [InlineData("<!DOCTYPE>", DocumentMode.Quirks)]
    [InlineData("", DocumentMode.Quirks)]
    [InlineData("<p>x</p><!DOCTYPE html>", DocumentMode.Quirks)]
    public void TheDoctypeSelectsTheMode(string markup, DocumentMode expected)
    {
        var result = _parser.ParseDocument(markup, CancellationToken.None);
        Assert.Equal(expected, result.Document.Mode);
    }

    [Fact]
    public void ElementsWithEqualAttributesShareThem()
    {
        const string Markup = "<p class='a b' o:x=1>1<p o:x=2 class='a b'>2<p CLASS='a&#32;b' o:x=1>3<svg o:x=1></svg><svg o:x=1></svg>";
        var paragraphs = _parser.ParseDocument(Markup, CancellationToken.None).Document.FindElementsByTagName("p");
        Assert.Same(paragraphs[0]!.Attributes, paragraphs[2]!.Attributes);
        Assert.NotSame(paragraphs[0]!.Attributes, paragraphs[1]!.Attributes);
        Assert.Same(paragraphs[2]!.ChildElements[0]!.Attributes, paragraphs[2]!.ChildElements[1]!.Attributes);
    }

    [Fact]
    public void ParsingStopsAtTheNodeLimit()
    {
        const int MaximumNodeCount = 1_000;
        const int FontCount = 50;

        // The complete result would have more than five million nodes.
        var fonts = string.Concat(Enumerable.Range(0, FontCount).Select(i => $"<font size={i}>"));
        var markup = "<p>" + fonts + Repeat("<p>x", LargeCount);
        var parser = new HtmlParser(new HtmlParserOptions(MaximumNodeCount, int.MaxValue));
        var result = parser.ParseDocument(markup, CancellationToken.None);
        Assert.Equal(HtmlParseOutcome.NodeLimitReached, result.Outcome);
        Assert.InRange(TreeSearch.CountNodes(result.Document), MaximumNodeCount, MaximumNodeCount + FontCount + 1);
        TreeCheck.Run(result.Document);
    }

    [Theory]
    [InlineData("<div>")]
    [InlineData("<b>")]
    [InlineData("<span>")]
    [InlineData("<template>")]
    [InlineData("<table><td>")]
    [InlineData("<svg>")]
    [InlineData("<object><b>")]
    [InlineData("<math><mi>")]
    public void ParsingStopsAtTheOpenElementLimit(string piece)
    {
        var markup = Repeat(piece, LargeCount) + "<i>end</i>";
        var result = _parser.ParseDocument(markup, CancellationToken.None);
        Assert.Equal(HtmlParseOutcome.OpenElementLimitReached, result.Outcome);
        Assert.NotNull(result.Document.Body);
        TreeCheck.Run(result.Document);

        var completeResult = _unlimitedParser.ParseDocument(markup, CancellationToken.None);
        Assert.Equal(HtmlParseOutcome.Complete, completeResult.Outcome);
        TreeCheck.Run(completeResult.Document);
    }

    // A generated report can leave one element open in every line. With a larger limit, all of it
    // appears.
    [Fact]
    public void AMissingEndTagInEveryLineLosesNothingWithALargerLimit()
    {
        var result = _unlimitedParser.ParseDocument(Repeat("<b>line<br>", LargeCount), CancellationToken.None);
        Assert.Equal(HtmlParseOutcome.Complete, result.Outcome);
        Assert.Equal(LargeCount, TreeSearch.FindAll(result.Document, HtmlTag.Br).Count);
    }

    [Fact]
    public void ElementsThatAreClosedDoNotCountAsOpen()
    {
        const int MaximumOpenElementCount = 5;
        var parser = new HtmlParser(new HtmlParserOptions(LargeCount, MaximumOpenElementCount));
        var result = parser.ParseDocument(Repeat("<p><b>x</b></p><br>", 100), CancellationToken.None);
        Assert.Equal(HtmlParseOutcome.Complete, result.Outcome);
    }

    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(1, 0, 1)]
    [InlineData(1, 1, 0)]
    [InlineData(-1, 1, 1)]
    public void ALimitIsAtLeastOne(int maximumNodeCount, int maximumOpenElementCount, int maximumTreeDepth)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new HtmlParserOptions(maximumNodeCount, maximumOpenElementCount, maximumTreeDepth));
    }

    [Fact]
    public void TheSmallestLimitsStillProduceAValidDocument()
    {
        var parser = new HtmlParser(new HtmlParserOptions(1, 1));
        var result = parser.ParseDocument("<!DOCTYPE html><title>x</title><p>y", CancellationToken.None);
        Assert.Equal(HtmlParseOutcome.NodeLimitReached, result.Outcome);
        Assert.Equal($"| <!DOCTYPE html>\n{EmptyDocument}", TreeLog.Describe(result.Document));
    }

    [Fact]
    public void ACanceledOperationStillProducesAValidDocument()
    {
        var canceled = new CancellationToken(true);
        var result = _parser.ParseDocument("<p>x", canceled);
        Assert.Equal(HtmlParseOutcome.Canceled, result.Outcome);
        Assert.Equal(EmptyDocument, TreeLog.Describe(result.Document));
    }

    [Fact]
    public void CancellationStopsARunningOperation()
    {
        // Each unknown end tag searches all of the open elements, so the complete operation would
        // last minutes.
        var markup = "<x><div>" + Repeat("<span>", LargeCount) + Repeat("</x>", 10 * LargeCount);
        using var source = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        var result = _unlimitedParser.ParseDocument(markup, source.Token);
        Assert.Equal(HtmlParseOutcome.Canceled, result.Outcome);
        TreeCheck.Run(result.Document);
    }

    [Fact]
    public void DeepElementsBecomeSiblings()
    {
        const int DivCount = 2_000;
        var result = _parser.ParseDocument(Repeat("<div>", DivCount), CancellationToken.None);
        Assert.Equal(HtmlParseOutcome.Complete, result.Outcome);
        var divs = TreeSearch.FindAll(result.Document, HtmlTag.Div);
        Assert.Equal(DivCount, divs.Count);
        Assert.Equal(MaximumDepth, divs.Max(CountLevels));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(1_500)]
    [InlineData(int.MaxValue)]
    public void TheTreeDepthIsConfigurable(int maximumTreeDepth)
    {
        const int DivCount = 2_000;
        var parser = new HtmlParser(new HtmlParserOptions(maximumTreeDepth: maximumTreeDepth));
        var document = parser.ParseDocument(Repeat("<div>", DivCount), CancellationToken.None).Document;
        TreeCheck.Run(document);
        var divs = TreeSearch.FindAll(document, HtmlTag.Div);
        Assert.Equal(DivCount, divs.Count);

        // The <html> and <body> elements count too. With the smallest limit, the elements end up
        // beside <body>.
        Assert.Equal(Math.Min(maximumTreeDepth + 1L, DivCount + 2L), divs.Max(CountLevels));
    }

    // Each case would last minutes if the time grew with the square of the input.
    [Fact]
    public void LongRepetitionsEnd()
    {
        var misplacedText = _parser.ParseDocument("<table>" + Repeat("a<tr>", LargeCount), CancellationToken.None);
        var text = Assert.IsType<Text>(misplacedText.Document.Body?.FirstChild);
        Assert.Equal(LargeCount, text.Data.Length);

        var tags = string.Concat(Enumerable.Range(0, LargeCount).Select(i => $"<body a{i}=1>"));
        var body = _parser.ParseDocument(tags, CancellationToken.None).Document.Body;
        Assert.Equal(LargeCount, body?.Attributes.Entries.Length);

        var attributes = string.Concat(Enumerable.Range(0, 2 * LargeCount).Select(i => $" a{i % LargeCount}={i}"));
        var paragraph = _parser.ParseDocument($"<p{attributes}>", CancellationToken.None).Document.Body?.FirstChild;
        var entries = Assert.IsType<ParagraphElement>(paragraph).Attributes.Entries;
        Assert.Equal(LargeCount, entries.Length);
        Assert.Equal("0", entries[0].Value);

        var endTags = _unlimitedParser.ParseDocument(Repeat("<span>", LargeCount) + Repeat("</b></li>", LargeCount) + "x", CancellationToken.None);
        Assert.Equal(HtmlParseOutcome.Complete, endTags.Outcome);
    }

    [Fact]
    public void RepeatedTagsAddAttributesToTheFirstOnes()
    {
        const string Markup = "<html a=1><body b=1>x<html a=2 c=3><body b=2 d=4><p><body d=5 e=6></p>";
        const string Expected = """
            | <html>
            |   a="1"
            |   c="3"
            |   <head>
            |   <body>
            |     b="1"
            |     d="4"
            |     e="6"
            |     "x"
            |     <p>
            """;
        var result = _parser.ParseDocument(Markup, CancellationToken.None);
        Assert.Equal(Expected, TreeLog.Describe(result.Document));
    }

    // Chromium does not repeat a formatting element that has the attribute "is".
    [Theory]
    [InlineData("<p><b>1<p>2", "| <p>\n|   <b>\n|     \"1\"\n| <p>\n|   <b>\n|     \"2\"")]
    [InlineData("<p><b is=x>1<p>2", "| <p>\n|   <b>\n|     is=\"x\"\n|     \"1\"\n| <p>\n|   \"2\"")]
    public void OpenFormattingContinuesInTheNextParagraph(string markup, string expected)
    {
        var context = new Document().CreateElement(HtmlTag.Div);
        var result = _parser.ParseFragment(markup, context, CancellationToken.None);
        Assert.Equal(expected, TreeLog.Describe(result.Fragment));
    }

    [Fact]
    public void AFragmentBelongsToTheDocumentOfItsContext()
    {
        var context = new Document().CreateElement(HtmlTag.Tr);
        var result = _parser.ParseFragment("<td>x", context, CancellationToken.None);
        Assert.Equal(HtmlParseOutcome.Complete, result.Outcome);
        Assert.Same(context.Document, result.Fragment.Document);
        Assert.Equal("| <td>\n|   \"x\"", TreeLog.Describe(result.Fragment));
        Assert.Null(context.FirstChild);
        TreeCheck.Run(result.Fragment);
    }

    // A form inside of another one is dropped, even if the outer one is only around the context.
    [Theory]
    [InlineData("<form><div></div></form>", "| \"x\"")]
    [InlineData("<div></div>", "| <form>\n|   \"x\"")]
    public void AFragmentKnowsTheFormAroundItsContext(string contextMarkup, string expected)
    {
        var document = _parser.ParseDocument(contextMarkup, CancellationToken.None).Document;
        var context = TreeSearch.FindAll(document, HtmlTag.Div).Single();
        var result = _parser.ParseFragment("<form>x", context, CancellationToken.None);
        Assert.Equal(expected, TreeLog.Describe(result.Fragment));
    }

    // Blink loses the text in this case, because it returns before the last step for the end of the
    // input.
    [Fact]
    public void AFragmentForColumnsKeepsTextInAnOpenTemplate()
    {
        var context = new Document().CreateElement(HtmlTag.Colgroup);
        var result = _parser.ParseFragment("<template><div><table>x", context, CancellationToken.None);
        const string Expected = """
            | <template>
            |   content
            |     <div>
            |       "x"
            |       <table>
            """;
        Assert.Equal(Expected, TreeLog.Describe(result.Fragment));
    }

    private static int CountLevels(Element element)
    {
        var count = 0;
        for (var current = element; current is not null; current = current.Parent as Element)
        {
            count++;
        }

        return count;
    }

    private static string Repeat(string text, int count)
    {
        return string.Concat(Enumerable.Repeat(text, count));
    }
}
