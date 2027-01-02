using System;
using System.Collections.Generic;
using System.Threading;
using HyperText.Dom;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class HtmlFragmentParserTests
{
    private readonly Document _document = new();
    private readonly List<string> _created = [];

    // The parts are separated by a vertical bar.
    [Theory]
    [InlineData("<p>one|</p><p>two</p>")]
    [InlineData("<p>one <b>two|three</b> four|five")]
    [InlineData("one|two|<br>three")]
    [InlineData("<b><p>one|</b>two</p>|three")]
    [InlineData("<title>one|</p>two</title>|<i>three")]
    [InlineData("<textarea>\n|\none</textarea>two")]
    [InlineData("<script>a = '<b>'|; b()</script>|c")]
    [InlineData("<table>one<tr><td>two|<td>three|</table>four")]
    [InlineData("<svg><title>|<b>one</b></title><path d='M0 0'/>|</svg>two")]
    [InlineData("<template><td>one|</template>two")]
    [InlineData("<plaintext>one|</plaintext><b>two")]
    [InlineData("||one|")]
    public void ThePartsHaveTheSameResultAsTheWholeText(string markup)
    {
        foreach (var tag in (HtmlTag[])[HtmlTag.Body, HtmlTag.Div, HtmlTag.Td, HtmlTag.Table, HtmlTag.Template, HtmlTag.Title])
        {
            var context = _document.CreateElement(tag);
            var parser = new HtmlFragmentParser(new HtmlParserOptions(), context);
            foreach (var part in markup.Split('|'))
            {
                Assert.Equal(HtmlParseOutcome.Complete, parser.Parse(part, CancellationToken.None));
            }

            var result = parser.Finish();
            var expected = new HtmlParser(new HtmlParserOptions()).ParseFragment(markup.Replace("|", ""), context, CancellationToken.None);
            Assert.Equal(HtmlParseOutcome.Complete, result.Outcome);
            Assert.Equal(TreeLog.Describe(expected.Fragment), TreeLog.Describe(result.Fragment));
        }
    }

    [Theory]
    [InlineData(HtmlTag.Body, "", true)]
    [InlineData(HtmlTag.Body, "one<br>", true)]
    [InlineData(HtmlTag.Body, "<p>one</p>", true)]
    [InlineData(HtmlTag.Body, "<p>one", false)]
    [InlineData(HtmlTag.Body, "<p><b>one</p>", false)]
    [InlineData(HtmlTag.Body, "<title>one", false)]
    [InlineData(HtmlTag.Body, "<table><tr><td>one", false)]
    [InlineData(HtmlTag.Table, "<tr><td>one</td></tr></tbody>", true)]
    [InlineData(HtmlTag.Table, "<tr><td>one</td></tr>", false)]
    public void OpenElementsAreReported(HtmlTag tag, string markup, bool expected)
    {
        var parser = CreateParser(tag);
        Assert.True(parser.IsComplete);
        parser.Parse(markup, CancellationToken.None);
        Assert.Equal(expected, parser.IsComplete);
    }

    // Elements that the markup does not contain, such as <tbody>, and copies do not count.
    [Theory]
    [InlineData("<p class=a>one<br>two</p>", "p 0, br 14")]
    [InlineData("<table><tr><td>one</table>", "table 0, tr 7, td 11")]
    [InlineData("<p><b>one<p>two", "p 0, b 3, p 9")]
    [InlineData("</b><td>one<body><!-- <i> --><i>", "i 29")]
    [InlineData("<form>one<form>two", "form 0")]
    [InlineData("<svg><foreignObject><p>", "svg 0, foreignObject 5, p 20")]
    [InlineData("<image src=a>", "img 0")]
    public void EachStartTagIsReportedWithItsPlace(string markup, string expected)
    {
        var parser = CreateParser(HtmlTag.Body);
        parser.Parse(markup, CancellationToken.None);
        Assert.Equal(expected, string.Join(", ", _created));
    }

    [Fact]
    public void ThePlaceRelatesToThePart()
    {
        var parser = CreateParser(HtmlTag.Body);
        parser.Parse("<ul><li>one", CancellationToken.None);
        parser.Parse("<li>two", CancellationToken.None);
        Assert.Equal(["ul 0", "li 4", "li 0"], _created);
    }

    [Fact]
    public void RemovedElementsAreNotReported()
    {
        var sanitizer = new HtmlSanitizer();
        var options = new HtmlParserOptions(sanitizer: sanitizer);
        var parser = new HtmlFragmentParser(options, _document.CreateElement(HtmlTag.Body), Record);
        parser.Parse("<p>one<script>two</script><b>three</b></p>", CancellationToken.None);
        Assert.Equal(["p 0", "b 26"], _created);
        Assert.Equal("<p>one<b>three</b></p>", parser.Finish().Fragment.InnerHtml);
    }

    [Fact]
    public void TheLimitsApplyToAllPartsTogether()
    {
        var options = new HtmlParserOptions(maximumNodeCount: 5);
        var parser = new HtmlFragmentParser(options, _document.CreateElement(HtmlTag.Body));
        Assert.Equal(HtmlParseOutcome.Complete, parser.Parse("<p>one</p>", CancellationToken.None));
        Assert.Equal(HtmlParseOutcome.NodeLimitReached, parser.Parse("<p>two<b><i><u>", CancellationToken.None));
        Assert.True(parser.IsComplete);
        Assert.Equal(HtmlParseOutcome.NodeLimitReached, parser.Parse("three", CancellationToken.None));
        var result = parser.Finish();
        Assert.Equal(HtmlParseOutcome.NodeLimitReached, result.Outcome);
        Assert.Equal("<p>one</p><p>two<b></b></p>", result.Fragment.InnerHtml);
    }

    [Fact]
    public void ACanceledParserKeepsItsNodes()
    {
        var parser = CreateParser(HtmlTag.Body);
        parser.Parse("<p>one", CancellationToken.None);
        Assert.Equal(HtmlParseOutcome.Canceled, parser.Parse("two", new CancellationToken(true)));
        Assert.Equal("<p>one</p>", parser.Finish().Fragment.InnerHtml);
    }

    [Fact]
    public void AFinishedFragmentDoesNotAcceptMoreParts()
    {
        var parser = CreateParser(HtmlTag.Body);
        Assert.Equal("", parser.Finish().Fragment.InnerHtml);
        Assert.Throws<InvalidOperationException>(() => parser.Parse("one", CancellationToken.None));
        Assert.Throws<InvalidOperationException>(parser.Finish);
    }

    private HtmlFragmentParser CreateParser(HtmlTag tag)
    {
        return new HtmlFragmentParser(new HtmlParserOptions(), _document.CreateElement(tag), Record);
    }

    private void Record(Element element, int position)
    {
        _created.Add($"{element.Name.LocalName} {position}");
    }
}
