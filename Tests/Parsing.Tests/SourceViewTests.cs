using System.Collections.Generic;
using System.Linq;
using System.Threading;
using HyperText.Dom;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class SourceViewTests
{
    private const int NodeLimit = 60;

    [Theory]
    [InlineData("a &amp; b", "a &amp; b")]
    [InlineData("<p>x</p>", "[html-tag:<p>]x[html-tag:</p>]")]
    [InlineData("<!DOCTYPE html><!--c--><?p d>", "[html-doctype:<!DOCTYPE html>][html-comment:<!--c-->][html-processing-instruction:<?p d>]")]
    [InlineData("<p a=\"b\" c>", "[html-tag:<p [html-attribute-name:a]=\"[html-attribute-value:b]\" [html-attribute-name:c]>]")]
    [InlineData("<p a = b/ =c='' />", "[html-tag:<p [html-attribute-name:a] = [html-attribute-value:b/] [html-attribute-name:=c]='' />]")]
    [InlineData("<title><b></title >x", "[html-tag:<title>]<b>[html-tag:</title >]x")]
    [InlineData("</></p a=b>", "[html-tag:</></p [html-attribute-name:a]=[html-attribute-value:b]>]")]
    [InlineData("x<p a='", "x[html-end-of-file:<p a=']")]
    public void EachKindOfMarkupHasAClass(string source, string expected)
    {
        Assert.Equal(expected, DescribeLines(source, true));
    }

    [Theory]
    [InlineData("a\nb", "a|b")]
    [InlineData("a\r\n\rb\n", "a|<br>|b|")]
    [InlineData("<!--a\n\nb-->", "[html-comment:<!--a]|<br>|[html-comment:b-->]")]
    [InlineData("<p\na=b>", "[html-tag:<p]|[html-tag:[html-attribute-name:a]=[html-attribute-value:b]>]")]
    public void EachLineHasARow(string source, string expected)
    {
        Assert.Equal(expected, DescribeLines(source, true));
    }

    [Theory]
    [InlineData("<a href=u>", "html-external-link", "u")]
    [InlineData("<img src=u>", "html-resource-link", "u")]
    [InlineData("<a href=\"a&amp;b\">", "html-external-link", "a&b")]
    [InlineData("<a href=\" java\nScript:x\">", "html-external-link", "about:blank|about:blank")]
    [InlineData("<img srcset=\"a 1x, b 2x\">", "html-resource-link", "a|b")]
    public void AddressesAreLinks(string source, string className, string expected)
    {
        var document = Parse(source, true).Document;
        var links = FindElements(document).Where(element => element.Tag is HtmlTag.A).ToList();
        Assert.All(links, link => Assert.Contains(className, link.Attributes.Classes));
        Assert.Equal(expected, string.Join('|', links.Select(link => link.GetAttribute(HtmlAttribute.Href))));
    }

    [Fact]
    public void OtherTextHasOnlyLineNumbers()
    {
        Assert.Equal("<p>|&lt;", DescribeLines("<p>\n&lt;", false));
        var numbers = FindElements(Parse("a\nb\nc", false).Document)
            .Where(element => element.Attributes.Classes.Contains("line-number"))
            .Select(element => element.GetAttribute(HtmlAttribute.Value));
        Assert.Equal(["1", "2", "3"], numbers);
    }

    [Fact]
    public void TheDocumentHasTheStructureOfABrowser()
    {
        const string Expected = """
            | <html>
            |   <head>
            |     <meta>
            |       content="light dark"
            |       name="color-scheme"
            |   <body>
            |     <div>
            |       class="line-gutter-backdrop"
            |     <form>
            |       autocomplete="off"
            |       <label>
            |         class="line-wrap-control"
            |         "Line wrap"
            |         <input>
            |           aria-label="Line wrap"
            |           type="checkbox"
            |     <div>
            |       class="source-container"
            |       <table>
            |         <tbody>
            |           <tr>
            |             <td>
            |               class="line-number"
            |               value="1"
            |             <td>
            |               class="line-content"
            |               "a"
            """;
        var document = Parse("a", true).Document;
        Assert.Equal(DocumentMode.NoQuirks, document.Mode);
        Assert.Equal(Expected, TreeLog.Describe(document));
    }

    [Fact]
    public void TheNodeLimitStopsALargeSource()
    {
        var parser = new HtmlParser(new HtmlParserOptions(NodeLimit, NodeLimit));
        var source = string.Concat(Enumerable.Repeat("<p>\n", NodeLimit));
        var result = parser.ParseSourceView(source, true, false, CancellationToken.None);
        Assert.Equal(HtmlParseOutcome.NodeLimitReached, result.Outcome);
    }

    [Fact]
    public void ACanceledOperationHasAValidTree()
    {
        var parser = new HtmlParser(new HtmlParserOptions());
        var result = parser.ParseSourceView("<p>", true, false, new CancellationToken(true));
        Assert.Equal(HtmlParseOutcome.Canceled, result.Outcome);
        TreeCheck.Run(result.Document);
    }

    private static HtmlDocumentParseResult Parse(string source, bool isMarkup)
    {
        var parser = new HtmlParser(new HtmlParserOptions());
        var result = parser.ParseSourceView(source, isMarkup, false, CancellationToken.None);
        Assert.Equal(HtmlParseOutcome.Complete, result.Outcome);
        TreeCheck.Run(result.Document);
        return result;
    }

    // Separates the lines with "|" and puts each colored part in brackets.
    private static string DescribeLines(string source, bool isMarkup)
    {
        var cells = FindElements(Parse(source, isMarkup).Document).Where(element => element.Attributes.Classes.Contains("line-content"));
        return string.Join('|', cells.Select(DescribeContent));
    }

    private static List<Element> FindElements(Document document)
    {
        var elements = new List<Element>();
        foreach (var node in document.Descendants)
        {
            if (node is Element element)
            {
                elements.Add(element);
            }
        }

        return elements;
    }

    private static string DescribeContent(ContainerNode parent)
    {
        var text = "";
        foreach (var child in parent.Children)
        {
            text += child switch
            {
                Text { Data: var data } => data,
                Element { Tag: HtmlTag.Br } => "<br>",
                Element element => $"[{element.Attributes.Classes[0]}:{DescribeContent(element)}]",
                _ => "?",
            };
        }

        return text;
    }
}
