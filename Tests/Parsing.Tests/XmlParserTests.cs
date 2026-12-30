using System.Text;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class XmlParserTests
{
    private const string XhtmlStart = "<!DOCTYPE html PUBLIC \"-//W3C//DTD XHTML 1.0 Strict//EN\" \"http://www.w3.org/TR/xhtml1/DTD/xhtml1-strict.dtd\">\n"
        + "<html xmlns=\"http://www.w3.org/1999/xhtml\" xml:lang=\"en\" lang=\"en\">\n<body>\n";

    private const string XhtmlEnd = "</body>\n</html>\n";

    private readonly XmlParser _parser = new(new XmlParserOptions());

    [Fact]
    public void ADocumentHasEveryKindOfNode()
    {
        const string Markup = """
            <?xml version="1.0" encoding="utf-8" standalone="no" ?>
            <!-- first -->
            <!DOCTYPE a:list SYSTEM 'list.dtd'>
            <?style  type="x" ?>
            <a:list xmlns:a="urn:a" xmlns="urn:b" one='"1"' a:two="&lt;2>">
            text &amp; more<item/><![CDATA[<b>&amp;]]><!----><?end?></a:list
            >
            <!-- last -->

            """;

        const string ExpectedTree = """
            | <!--  first  -->
            | <!DOCTYPE a:list "" "list.dtd">
            | <?style type="x" ?>
            | <{urn:a} list>
            |   one=""1""
            |   xmlns a="urn:a"
            |   xmlns xmlns="urn:b"
            |   {urn:a} two="<2>"
            |   "
            text & more"
            |   <{urn:b} item>
            |   <![CDATA[<b>&amp;]]>
            |   <!--  -->
            |   <?end ?>
            | <!--  last  -->
            """;

        var document = ParseValid(Markup);
        Assert.Equal(ExpectedTree, TreeLog.Describe(document));
        Assert.True(document.IsXml);
        Assert.Equal("application/xml", document.ContentType);
        Assert.Equal("a:list", document.DocumentElement!.NodeName);
        TreeCheck.Run(document);
    }

    [Fact]
    public void KnownNamespacesHaveTheirOwnClasses()
    {
        var document = ParseValid("<h:p xmlns:h='http://www.w3.org/1999/xhtml' xmlns:xlink='http://www.w3.org/1999/xlink'><svg xmlns='http://www.w3.org/2000/svg' xlink:href='#a'/><h:P/><p/></h:p>");
        const string ExpectedTree = """
            | <p>
            |   xmlns h="http://www.w3.org/1999/xhtml"
            |   xmlns xlink="http://www.w3.org/1999/xlink"
            |   <svg svg>
            |     xlink href="#a"
            |     xmlns xmlns="http://www.w3.org/2000/svg"
            |   <P>
            |   <p>
            """;
        Assert.Equal(ExpectedTree, TreeLog.Describe(document));

        // XML is case-sensitive, and an element outside of every namespace is not a part of HTML.
        var paragraph = document.DocumentElement!;
        Assert.Equal(HtmlTag.P, paragraph.Tag);
        Assert.Equal(HtmlTag.Unknown, paragraph.ChildElements[1]!.Tag);
        Assert.Equal(HtmlTag.Unknown, paragraph.ChildElements[2]!.Tag);
        Assert.Null(paragraph.ChildElements[2]!.Name.NamespaceAddress);
    }

    [Theory]
    [InlineData("<a>\r\n\t<b>x</b></a>", "\n\tx")]
    [InlineData("<a>\r\t<b>x</b></a>", "\n\tx")]
    [InlineData("<a>\r\r\n\n</a>", "\n\n\n")]
    [InlineData("<a>&#13;&#10;&#xd;</a>", "\r\n\r")]
    [InlineData("<a>\u0085\u2028</a>", "\u0085\u2028")]
    [InlineData("<a>1<!-- 2 -->3</a>", "13")]
    [InlineData("<a>]] > ]&gt;</a>", "]] > ]>")]
    [InlineData("<a>&#x1F600;&#128512;\U0001F600</a>", "\U0001F600\U0001F600\U0001F600")]
    [InlineData("<a><![CDATA[works \U0001F525]]></a>", "works \U0001F525")]
    [InlineData("\uFEFF<?xml version='1.0'?><a>b</a>", "b")]
    [InlineData("\uFEFF<a>b</a>", "b")]
    [InlineData("<a><![CDATA[]]]]><![CDATA[>]]></a>", "]]>")]
    public void TextIsNormalized(string markup, string expectedText)
    {
        Assert.Equal(expectedText, ParseValid(markup).DocumentElement!.TextContent);
    }

    // An attribute of a test cannot contain half of a pair, so this one has its own method.
    [Fact]
    public void HalfOfASurrogatePairIsOnlyAnErrorInAFragment()
    {
        var root = ParseValid("<a><![CDATA[broken \uD83C]]>\uDD25</a>").DocumentElement!;
        Assert.Equal("broken \uFFFD\uFFFD", root.TextContent);
        Assert.Equal(XmlParseOutcome.Invalid, _parser.ParseFragment("\uD800", root, CancellationToken.None).Outcome);
        Assert.Throws<DomException>(() => root.InnerHtml = "\uD800");
    }

    [Theory]
    [InlineData("<a b=' 1\t2\n3\r\n4 '/>", " 1 2 3 4 ")]
    [InlineData("<a b='&#9;&#10;&#13;&#32;'/>", "\t\n\r ")]
    [InlineData("<a b='\"&apos;&quot;&#62;>'/>", "\"'\">>")]
    [InlineData("<a b=\"'\"/>", "'")]
    [InlineData("<a b = '1' />", "1")]
    [InlineData("<a\nb\n=\n''\n></a\n>", "")]
    public void AttributeValuesAreNormalized(string markup, string expectedValue)
    {
        Assert.Equal(expectedValue, ParseValid(markup).DocumentElement!.GetAttribute("b"));
    }

    // From the Web Platform Tests, xml/xml-prolog-accepted-versions.html.
    [Theory]
    [InlineData("1.0", true)]
    [InlineData("1.1", true)]
    [InlineData("1.2", true)]
    [InlineData("1.7", true)]
    [InlineData("1.1075", true)]
    [InlineData("1.000", true)]
    [InlineData("10.0", false)]
    [InlineData("100", false)]
    [InlineData("2.0", false)]
    [InlineData("17.0", false)]
    [InlineData("1.", false)]
    [InlineData("1.0a", false)]
    [InlineData("", false)]
    public void EveryFirstVersionIsAccepted(string version, bool isValid)
    {
        var result = Parse($"<?xml version=\"{version}\"?>\n<a></a>");
        Assert.Equal(isValid, result.Outcome is XmlParseOutcome.Complete);
        Assert.Equal(isValid, result.Document.DocumentElement is not null);
    }

    // The parser stops at this place.
    [Theory]
    [InlineData("", 1, 1)]
    [InlineData("  \n ", 2, 2)]
    [InlineData("a", 1, 1)]
    [InlineData(" <?xml version='1.0'?><a/>", 1, 7)]
    [InlineData("<?xml?><a/>", 1, 6)]
    [InlineData("<?xml encoding='utf-8'?><a/>", 1, 7)]
    [InlineData("<?xml version='1.0'encoding='utf-8'?><a/>", 1, 20)]
    [InlineData("<?xml version='1.0' encoding='8bit'?><a/>", 1, 36)]
    [InlineData("<?xml version='1.0' standalone='maybe'?><a/>", 1, 39)]
    [InlineData("<?xml version='1.0' standalone='yes' encoding='utf-8'?><a/>", 1, 38)]
    [InlineData("<a/>b", 1, 5)]
    [InlineData("<a/><b/>", 1, 5)]
    [InlineData("<a/>&amp;", 1, 5)]
    [InlineData("<a/><![CDATA[b]]>", 1, 14)]
    [InlineData("<a/><!DOCTYPE a>", 1, 14)]
    [InlineData("<!DOCTYPE a><!DOCTYPE a><a/>", 1, 22)]
    [InlineData("<!DOCTYPE><a/>", 1, 10)]
    [InlineData("<!doctype a><a/>", 1, 2)]
    [InlineData("<a><b></a></b>", 1, 10)]
    [InlineData("<a>\n<b>", 2, 4)]
    [InlineData("</a>", 1, 4)]
    [InlineData("<a></a b>", 1, 8)]
    [InlineData("<a></ a>", 1, 6)]
    [InlineData("< a/>", 1, 2)]
    [InlineData("<1/>", 1, 2)]
    [InlineData("<a b/>", 1, 5)]
    [InlineData("<a b=1/>", 1, 6)]
    [InlineData("<a b='1/>", 1, 10)]
    [InlineData("<a b='1/>\n<c>\n", 2, 1)]
    [InlineData("<a b='1'c='2'/>", 1, 9)]
    [InlineData("<a b='1' b='1'/>", 1, 11)]
    [InlineData("<a b='<'/>", 1, 7)]
    [InlineData("<a ='1'/>", 1, 4)]
    [InlineData("<a / >", 1, 4)]
    [InlineData("<a", 1, 3)]
    [InlineData("<a>&b;</a>", 1, 7)]
    [InlineData("<a>&nbsp;</a>", 1, 10)]
    [InlineData("<a>&amp</a>", 1, 8)]
    [InlineData("<a>& </a>", 1, 5)]
    [InlineData("<a>&#;</a>", 1, 6)]
    [InlineData("<a>&#xg;</a>", 1, 7)]
    [InlineData("<a>&#X41;</a>", 1, 6)]
    [InlineData("<a>&#0;</a>", 1, 8)]
    [InlineData("<a>&#xD800;</a>", 1, 12)]
    [InlineData("<a>&#xFFFF;</a>", 1, 12)]
    [InlineData("<a>&#99999999999999999999;</a>", 1, 27)]
    [InlineData("<a>b]]>c</a>", 1, 5)]
    [InlineData("<a><!-- -- --></a>", 1, 11)]
    [InlineData("<a><!-- ---></a>", 1, 11)]
    [InlineData("<a><!-- </a>", 1, 13)]
    [InlineData("<a><![CDATA[b</a>", 1, 18)]
    [InlineData("<a><![cdata[b]]></a>", 1, 5)]
    [InlineData("<a><?xml?></a>", 1, 9)]
    [InlineData("<a><?XmL b?></a>", 1, 9)]
    [InlineData("<a><? b?></a>", 1, 6)]
    [InlineData("<a><?b></a>", 1, 7)]
    [InlineData("<a><?b c></a>", 1, 14)]
    [InlineData("<a>\u0001</a>", 1, 4)]
    [InlineData("<a>b\n\uFFFE</a>", 2, 1)]
    [InlineData("<a b='\u0000'/>", 1, 7)]
    public void AnErrorEndsTheDocument(string markup, int expectedLine, int expectedColumn)
    {
        var result = Parse(markup);
        Assert.Equal(XmlParseOutcome.Invalid, result.Outcome);
        Assert.NotEmpty(result.Error!.Message);
        Assert.Equal((expectedLine, expectedColumn), (result.Error.Line, result.Error.Column));
        TreeCheck.Run(result.Document);
    }

    [Fact]
    public void EverythingBeforeAnErrorStays()
    {
        var result = Parse("<a><b c='1'>text</b>more &amp; <d>&e;</d></a>");
        const string ExpectedTree = """
            | <a>
            |   <b>
            |     c="1"
            |     "text"
            |   "more & "
            |   <d>
            """;
        Assert.Equal(ExpectedTree, TreeLog.Describe(result.Document));
        Assert.Equal("Line 1, column 38: The entity 'e' is not declared.", result.Error!.ToString());
    }

    // Such an error is reported, but does not stop the parser.
    [Theory]
    [InlineData("<a:b/>", "a:b", null)]
    [InlineData("<b a:c='1'/>", "b", null)]
    [InlineData("<b :c='1'/>", "b", null)]
    [InlineData("<b a:='1'/>", "b", null)]
    [InlineData("<b xmlns:='urn:x'/>", "b", null)]
    [InlineData("<b xmlns:a=''/>", "b", null)]
    [InlineData("<b xmlns:xmlns=''/>", "b", null)]
    [InlineData("<b xmlns:xmlns='urn:x'/>", "b", null)]
    [InlineData("<b xmlns:xml='urn:x'/>", "b", null)]
    [InlineData("<b xmlns:a='http://www.w3.org/XML/1998/namespace'/>", "b", null)]
    [InlineData("<b xmlns='http://www.w3.org/XML/1998/namespace'/>", "b", null)]
    [InlineData("<b xmlns='http://www.w3.org/2000/xmlns/'/>", "b", null)]
    [InlineData("<c:b xmlns:c='urn:c' xmlns:d='urn:c' c:e='1' d:e='2'/>", "b", "urn:c")]
    [InlineData("<b><?x:y z?></b>", "b", null)]
    public void ANamespaceErrorDoesNotStopTheParser(string markup, string expectedName, string? expectedAddress)
    {
        var result = Parse(markup);
        Assert.Equal(XmlParseOutcome.Complete, result.Outcome);
        Assert.NotNull(result.Error);
        var name = result.Document.DocumentElement!.Name;
        Assert.Equal((expectedName, expectedAddress), (name.LocalName, name.NamespaceAddress));
        TreeCheck.Run(result.Document);
    }

    [Fact]
    public void ADeclarationOnlyCountsInsideOfItsElement()
    {
        var document = ParseValid("<a xmlns='urn:1' xmlns:p='urn:1'><b xmlns='urn:2' xmlns:p='urn:3'><c/><p:c/></b><c/><p:c/><c xmlns=''><c/></c><xml:c xml:d='1' xmlns:xml='http://www.w3.org/XML/1998/namespace'/></a>");
        var addresses = new StringBuilder();
        foreach (var element in TreeSearch.FindAll(document, HtmlTag.Unknown))
        {
            addresses.Append(element.Name.LocalName).Append('=').Append(element.Name.NamespaceAddress).Append(' ');
        }

        Assert.Equal("a=urn:1 b=urn:2 c=urn:2 c=urn:3 c=urn:1 c=urn:1 c= c= c=http://www.w3.org/XML/1998/namespace ", addresses.ToString());
    }

    // From the Web Platform Tests, xml/retain_redundant_xmlns.html and xml/retain_undeclared_xmlns.html.
    [Theory]
    [InlineData("<root xmlns=\"http://example.com\"><child xmlns=\"http://example.com\"/></root>", "xmlns", "http://example.com")]
    [InlineData("<root xmlns:p=\"http://example.com\"><child xmlns:p=\"http://example.com\"/></root>", "xmlns:p", "http://example.com")]
    [InlineData("<s:a xmlns:s=\"urn:soap\"><child xmlns=\"\"><id>42</id></child></s:a>", "xmlns", "")]
    [InlineData("<root><child xmlns=\"\"/></root>", "xmlns", "")]
    [InlineData("<root xmlns=\"urn:default\"><child xmlns=\"\"/></root>", "xmlns", "")]
    public void SuperfluousDeclarationsStay(string markup, string attributeName, string expectedValue)
    {
        var child = ParseValid(markup).DocumentElement!.FirstElementChild!;
        Assert.Equal(expectedValue, child.GetAttribute(attributeName));
    }

    [Fact]
    public void ElementsOfHtmlBehaveAsInAPage()
    {
        var document = ParseValid(XhtmlStart + "<template><p>a</p></template><select><option>1</option><option selected=''>2</option></select><script>1</script>" + XhtmlEnd);
        Assert.Equal(DocumentMode.NoQuirks, document.Mode);
        var body = document.Body!;
        var template = Assert.IsType<TemplateElement>(body.ChildElements[0]);
        Assert.False(template.HasChildren);
        Assert.Equal("a", template.Contents.TextContent);
        Assert.Equal(1, Assert.IsType<SelectElement>(body.ChildElements[1]).SelectedIndex);
        Assert.False(Assert.IsType<ScriptElement>(body.ChildElements[2]).ForcesAsynchronous);
        TreeCheck.Run(document);
    }

    // From the Web Platform Tests, domparsing/DOMParser-parseFromString-xml-parsererror.html.
    [Theory]
    [InlineData("<span x:test=\"testing\">1</span>")]
    [InlineData("< span>2</span>")]
    [InlineData("<span :test=\"testing\">3</span>")]
    [InlineData("<span><em>4</span></em>")]
    [InlineData("<span>5")]
    [InlineData("6</span>")]
    [InlineData("<span>7< /span>")]
    [InlineData("<span>8</ span>")]
    [InlineData("<span novalue>9</span>")]
    [InlineData("<span =\"noattr\">10</span>")]
    [InlineData("<span ::=\"test\">11</span>")]
    [InlineData("<span xmlns:=\"urn:x-test:test\">12</span>")]
    [InlineData("<span xmlns:xmlns=\"\">13</span>")]
    [InlineData("<span data-test=testing>14</span>")]
    [InlineData("15<span")]
    [InlineData("<8:test xmlns:8=\"urn:x-test:test\">16</8:test>")]
    [InlineData("<span xmlns:p1 xmlns:p2=\"urn:x-test:test\"/>17")]
    public void AnErrorCanBeShownInThePage(string markup)
    {
        var parser = new XmlParser(new XmlParserOptions(1000, 1000, true));
        var result = parser.ParseDocument(XhtmlStart + markup + XhtmlEnd, Document.XhtmlContentType, CancellationToken.None);
        Assert.NotNull(result.Error);
        var box = result.Document.DocumentElement!.FirstElementChild!;
        Assert.Equal("parsererror", box.Name.LocalName);
        Assert.Contains($"error on line {result.Error.Line} at column {result.Error.Column}: ", box.TextContent);
        TreeCheck.Run(result.Document);
    }

    [Fact]
    public void AnErrorInAnImageIsShownInAPage()
    {
        var parser = new XmlParser(new XmlParserOptions(1000, 1000, true));
        var image = parser.ParseDocument("<!--a--><svg xmlns='http://www.w3.org/2000/svg'><g>", Document.SvgContentType, CancellationToken.None).Document;
        var html = image.DocumentElement!;
        Assert.Equal(HtmlTag.Html, html.Tag);
        Assert.Equal(HtmlTag.Head, html.FirstElementChild!.Tag);
        Assert.Equal("parsererror", image.Body!.FirstElementChild!.Name.LocalName);
        Assert.Equal("svg", image.Body.LastElementChild!.Name.LocalName);
        TreeCheck.Run(image);

        var empty = parser.ParseDocument("", Document.XmlContentType, CancellationToken.None).Document;
        Assert.Equal("parsererror", empty.Body!.FirstElementChild!.Name.LocalName);
    }

    [Fact]
    public void AFragmentKnowsThePrefixesAroundIt()
    {
        var context = ParseValid("<a xmlns='urn:1' xmlns:p='urn:2'><q:b xmlns:q='urn:3' xmlns:p='urn:4'/></a>").DocumentElement!.FirstElementChild!;
        var result = _parser.ParseFragment("1<p:c/><q:c/><c/>2<!--3-->", context, CancellationToken.None);
        const string ExpectedTree = """
            | "1"
            | <{urn:4} c>
            | <{urn:3} c>
            | <{urn:1} c>
            | "2"
            | <!-- 3 -->
            """;
        Assert.Equal(XmlParseOutcome.Complete, result.Outcome);
        Assert.Null(result.Error);
        Assert.Equal(ExpectedTree, TreeLog.Describe(result.Fragment));
        Assert.Same(context.Document, result.Fragment.Document);
        Assert.False(context.HasChildren);
    }

    [Theory]
    [InlineData("<?xml version='1.0'?><a/>")]
    [InlineData("<!DOCTYPE a><a/>")]
    [InlineData("<a>")]
    [InlineData("</a>")]
    [InlineData("a</b><b>c")]
    [InlineData("a]]>")]
    [InlineData("&nbsp;")]
    public void SomeMarkupIsNotPossibleInAFragment(string markup)
    {
        var context = ParseValid("<b/>").DocumentElement!;
        Assert.Equal(XmlParseOutcome.Invalid, _parser.ParseFragment(markup, context, CancellationToken.None).Outcome);
    }

    [Fact]
    public void TheParserStopsAtItsLimits()
    {
        var parser = new XmlParser(new XmlParserOptions(3, 1000, false));
        var result = parser.ParseDocument("<a><b/><b/><b/><b/></a>", Document.XmlContentType, CancellationToken.None);
        Assert.Equal(XmlParseOutcome.NodeLimitReached, result.Outcome);
        Assert.Equal(3, TreeSearch.CountNodes(result.Document));

        using var source = new CancellationTokenSource();
        source.Cancel();
        Assert.Equal(XmlParseOutcome.Canceled, _parser.ParseDocument("<a/>", Document.XmlContentType, source.Token).Outcome);
    }

    [Fact]
    public void ADeepTreeAndManyAttributesArePossible()
    {
        const int Depth = 100_000;
        var markup = new StringBuilder();
        for (var i = 0; i < Depth; i++)
        {
            markup.Append("<a>");
        }

        for (var i = 0; i < Depth; i++)
        {
            markup.Append("</a>");
        }

        var document = ParseValid(markup.ToString());
        Assert.Equal(Depth, TreeSearch.CountNodes(document));

        // Only the innermost element is empty.
        var expectedMarkup = markup.ToString().Replace("<a></a>", "<a/>");
        Assert.Equal(expectedMarkup, XmlSerializer.Serialize(document));

        const int AttributeCount = 20_000;
        markup.Clear().Append("<a");
        for (var i = 0; i < AttributeCount; i++)
        {
            markup.Append(" b").Append(i).Append("='1'");
        }

        var tag = markup.ToString();
        Assert.Equal(AttributeCount, ParseValid($"{tag}/>").DocumentElement!.Attributes.Entries.Length);
        Assert.Equal(XmlParseOutcome.Invalid, Parse($"{tag} b7=''/>").Outcome);
    }

    private Document ParseValid(string markup)
    {
        var result = Parse(markup);
        Assert.Null(result.Error);
        Assert.Equal(XmlParseOutcome.Complete, result.Outcome);
        return result.Document;
    }

    private XmlDocumentParseResult Parse(string markup)
    {
        return _parser.ParseDocument(markup, Document.XmlContentType, CancellationToken.None);
    }
}
