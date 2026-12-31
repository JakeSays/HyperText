using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.XPath;
using Xunit;

namespace HyperText.Parsing.Tests;

// Many cases are from the Web Platform Tests, in the directory domxpath.
public sealed class XPathTests
{
    private const string Xhtml = "http://www.w3.org/1999/xhtml";

    // The elements have the ids 1 to 9 in document order.
    private const string Sample = "<a id='1' xmlns:p='urn:p'>x<b id='2' p:c='C'><c id='3'>1</c><c id='4'>2</c><!--n--></b><?i j?><p:b id='5' xml:lang='en-US'><c id='6'>3<d id='7'/></c></p:b>y<b id='8'><c id='9'> 4 </c></b></a>";

    [Theory]
    [InlineData("/", "#document")]
    [InlineData("/a", "1")]
    [InlineData("/*", "1")]
    [InlineData("//c", "3 4 6 9")]
    [InlineData("//b/c", "3 4 9")]
    [InlineData("//p:b/c", "6")]
    [InlineData("//p:*", "5")]
    [InlineData("//*", "1 2 3 4 5 6 7 8 9")]
    [InlineData("//c[1]", "3 6 9")]
    [InlineData("(//c)[1]", "3")]
    [InlineData("(//c)[last()]", "9")]
    [InlineData("//c[last()]", "4 6 9")]
    [InlineData("//c[position() > 1]", "4")]
    [InlineData("//c[2][1]", "4")]
    [InlineData("//c[1][2]", "")]
    [InlineData("//c[0]", "")]
    [InlineData("//c[1.5]", "")]
    [InlineData("//c[-1]", "")]
    [InlineData("//c[. > 1][1]", "4 6 9")]
    [InlineData("//c[1][. > 1]", "6 9")]
    [InlineData("//c[true()]", "3 4 6 9")]
    [InlineData("//c[@id][@id='6']", "6")]
    [InlineData("//c[@id=6 or @id=9]", "6 9")]
    [InlineData("//c[count(preceding-sibling::*) = 1]", "4")]
    [InlineData("//c[position() = last()]", "4 6 9")]
    [InlineData("//c[number(@id) - 2]", "3 4")]
    [InlineData("//d/ancestor::*", "1 5 6")]
    [InlineData("//d/ancestor::*[1]", "6")]
    [InlineData("//d/ancestor::*[last()]", "1")]
    [InlineData("//d/ancestor-or-self::*[2]", "6")]
    [InlineData("//d/ancestor::node()", "#document 1 5 6")]
    [InlineData("//d/..", "6")]
    [InlineData("//c/..", "2 5 8")]
    [InlineData("//c/parent::b", "2 8")]
    [InlineData("//c/parent::p:b", "5")]
    [InlineData("//b[1]/following::c", "6 9")]
    [InlineData("//c[1]/following::c[1]", "4 9")]
    [InlineData("//p:b/preceding::*", "2 3 4")]
    [InlineData("//p:b/preceding::*[1]", "4")]
    [InlineData("//d/preceding::node()", "#text 2 3 #text 4 #text #comment i #text")]
    [InlineData("//b/following-sibling::*", "5 8")]
    [InlineData("//b[2]/preceding-sibling::*[1]", "5")]
    [InlineData("//b[2]/preceding-sibling::node()[1]", "#text")]
    [InlineData("//c/preceding-sibling::c", "3")]
    [InlineData("//b/descendant::c", "3 4 9")]
    [InlineData("//*/descendant::d", "7")]
    [InlineData("//*/descendant-or-self::d", "7")]
    [InlineData("//*/descendant::*[1]", "2 3 6 7 9")]
    [InlineData("//c/self::node()[2]", "")]
    [InlineData("//text()", "#text #text #text #text #text #text")]
    [InlineData("//comment()", "#comment")]
    [InlineData("//processing-instruction()", "i")]
    [InlineData("//processing-instruction('i')", "i")]
    [InlineData("//processing-instruction( \"k\" )", "")]
    [InlineData("//b/node()", "3 4 #comment 9")]
    [InlineData("/node()", "1")]
    [InlineData("//b/@*", "id p:c id")]
    [InlineData("//@p:c", "p:c")]
    [InlineData("//@p:*", "p:c")]
    [InlineData("//@c", "")]
    [InlineData("//@xml:lang/..", "5")]
    [InlineData("//@p:c/following::*[1]", "3")]
    [InlineData("//@p:c/ancestor-or-self::node()", "#document 1 2 p:c")]
    [InlineData("//@p:c/following-sibling::node() | //@p:c/node()", "")]
    [InlineData("//@p:c/self::p:c", "")]
    [InlineData("//@p:c/self::node()", "p:c")]
    [InlineData("//@p:c/preceding::node()", "#text")]
    [InlineData("/a/attribute::id", "id")]
    [InlineData("/a/attribute::xmlns:p | /a/@*[name() = 'xmlns:p']", "")]
    [InlineData("//namespace::*", "")]
    [InlineData("//d | //b | //b", "2 7 8")]
    [InlineData("(//d | //b)[2]", "7")]
    [InlineData("(//b/c)/d | (//c)[3]/d", "7")]
    [InlineData("(//b)//c", "3 4 9")]
    [InlineData("//b[c = 4]", "8")]
    [InlineData("//b[c != 1]", "2 8")]
    [InlineData("//b[not(c = 1)]", "8")]
    [InlineData("//*[c]", "2 5 8")]
    [InlineData("//*[c[2]]", "2")]
    [InlineData("//*[lang('en')]", "5 6 7")]
    [InlineData("id('3 9 3 x')", "3 9")]
    [InlineData("id(//c[2]/@id)", "4")]
    [InlineData("id(//c)/@id", "id id id id")]
    [InlineData("id('5')//d", "7")]
    [InlineData("//*[self::d or self::p:b]", "5 7")]
    [InlineData("//c[../@id = 2]", "3 4")]
    [InlineData("  // c [ 1 ] / ..  ", "2 5 8")]
    [InlineData("//child::c/parent :: *", "2 5 8")]
    [InlineData("//c[preceding::c[1] = 2]", "6")]
    public void NodesAreFound(string expression, string expectedNodes)
    {
        var document = ParseXml(Sample);
        var parsedExpression = XPathExpression.Parse(expression, document.DocumentElement!.LookupNamespace);
        Assert.Equal(XPathResultKind.Nodes, parsedExpression.Kind);
        var nodes = parsedExpression.FindNodes(document);
        Assert.Equal(expectedNodes, string.Join(' ', nodes.Select(Describe)));
        Assert.Equal(nodes, parsedExpression.Evaluate(document).Nodes);
        Assert.Same(nodes.FirstOrDefault(), parsedExpression.FindFirstNode(document));
        Assert.Equal(nodes.Length > 0, parsedExpression.Evaluate(document).ConvertToBoolean());
    }

    // The context node is the first element b.
    [Theory]
    [InlineData("1 + 2 * 3", "7")]
    [InlineData("(1 + 2) * 3", "9")]
    [InlineData("7 - 2 - 1", "4")]
    [InlineData("8 div 2 div 2", "2")]
    [InlineData("1 div 3", "0.3333333333333333")]
    [InlineData("1 div 0", "Infinity")]
    [InlineData("-1 div 0", "-Infinity")]
    [InlineData("0 div 0", "NaN")]
    [InlineData("5 mod 2", "1")]
    [InlineData("5 mod -2", "1")]
    [InlineData("-5 mod 2", "-1")]
    [InlineData("1.5 mod 0.5", "0")]
    [InlineData("--5", "5")]
    [InlineData("- - -5", "-5")]
    [InlineData("-c", "-1")]
    [InlineData("-(-c | c)", "1")]
    [InlineData(".5 + 5.", "5.5")]
    [InlineData("123456789012345680000", "123456789012345680000")]
    [InlineData("0.0000001", "0.0000001")]
    [InlineData("-0.00000012", "-0.00000012")]
    [InlineData("100000000000000000000 * 1.5", "150000000000000000000")]
    [InlineData("-0", "0")]
    [InlineData("true() + 1", "2")]
    [InlineData("'a' + 1", "NaN")]
    [InlineData("' 12 ' + 1", "13")]
    [InlineData("'-.5' * 2", "-1")]
    [InlineData("number('1e3')", "NaN")]
    [InlineData("number('+1')", "NaN")]
    [InlineData("number('- 1')", "NaN")]
    [InlineData("number('')", "NaN")]
    [InlineData("number('.')", "NaN")]
    [InlineData("number('1.2.3')", "NaN")]
    [InlineData("number(true())", "1")]
    [InlineData("number()", "12")]
    [InlineData("number(c[2])", "2")]
    [InlineData("count(c)", "2")]
    [InlineData("count((c)[1]) + count(c)", "3")]
    [InlineData("sum(c)", "3")]
    [InlineData("sum(//c)", "10")]
    [InlineData("sum(//b)", "16")]
    [InlineData("sum(x)", "0")]
    [InlineData("floor(-1.5)", "-2")]
    [InlineData("ceiling(-1.5)", "-1")]
    [InlineData("round(1.5)", "2")]
    [InlineData("round(2.5)", "3")]
    [InlineData("round(-1.5)", "-1")]
    [InlineData("round(-2.5)", "-2")]
    [InlineData("1 div round(-0.2)", "-Infinity")]
    [InlineData("round(0.49999999999999994)", "0")]
    [InlineData("round('x')", "NaN")]
    [InlineData("position()", "1")]
    [InlineData("last()", "1")]
    [InlineData("string-length()", "2")]
    [InlineData("string-length('\u00E4\U0001F600')", "2")]
    [InlineData("string()", "12")]
    [InlineData("string(x)", "")]
    [InlineData("string(//c[3 - 1])", "2")]
    [InlineData("string(/)", "x123y 4 ")]
    [InlineData("string(comment())", "n")]
    [InlineData("string(//processing-instruction())", "j")]
    [InlineData("string(1 = 1)", "true")]
    [InlineData("concat('a', 1, true(), c, @p:c)", "a1true1C")]
    [InlineData("concat((../b)[2], ./c[2])", " 4 2")]
    [InlineData("starts-with('abc', 'ab')", "true")]
    [InlineData("starts-with('abc', '')", "true")]
    [InlineData("starts-with(@p:c, 'C')", "true")]
    [InlineData("contains('abc', 'bc')", "true")]
    [InlineData("contains('abc', 'B')", "false")]
    [InlineData("contains('', '')", "true")]
    [InlineData("substring-before('1999/04/01', '/')", "1999")]
    [InlineData("substring-before('abc', 'x')", "")]
    [InlineData("substring-after('1999/04/01', '/')", "04/01")]
    [InlineData("substring-after('abc', '')", "abc")]
    [InlineData("substring-after('abc', 'x')", "")]
    [InlineData("substring('12345', 2, 3)", "234")]
    [InlineData("substring('12345', 2)", "2345")]
    [InlineData("substring('12345', 1.5, 2.6)", "234")]
    [InlineData("substring('12345', 0, 3)", "12")]
    [InlineData("substring('12345', 0 div 0, 3)", "")]
    [InlineData("substring('12345', 1, 0 div 0)", "")]
    [InlineData("substring('12345', -42, 1 div 0)", "12345")]
    [InlineData("substring('12345', -1 div 0, 1 div 0)", "")]
    [InlineData("substring('a\U0001F600b', 2, 1)", "\U0001F600")]
    [InlineData("normalize-space(' a \t  b\r\nc ')", "a b c")]
    [InlineData("normalize-space('y\u000B\u000C\u00A0z\u3000')", "y\u000B\u000C\u00A0z\u3000")]
    [InlineData("normalize-space()", "12")]
    [InlineData("translate('bar', 'abc', 'ABC')", "BAr")]
    [InlineData("translate('--aaa--', 'abc-', 'ABC')", "AAA")]
    [InlineData("translate('aa', 'aa', 'bc')", "bb")]
    [InlineData("translate('a\U0001F600', '\U0001F600a', 'x\U0001F601')", "\U0001F601x")]
    [InlineData("name()", "b")]
    [InlineData("name(//p:b)", "p:b")]
    [InlineData("local-name(//p:b)", "b")]
    [InlineData("namespace-uri(//p:b)", "urn:p")]
    [InlineData("name(@p:c)", "p:c")]
    [InlineData("local-name(@p:c)", "c")]
    [InlineData("namespace-uri(@p:c)", "urn:p")]
    [InlineData("namespace-uri()", "")]
    [InlineData("name(//processing-instruction())", "i")]
    [InlineData("name(/) = '' and name(x) = '' and name(text()) = ''", "true")]
    [InlineData("boolean(0)", "false")]
    [InlineData("boolean(0 div 0)", "false")]
    [InlineData("boolean(-1)", "true")]
    [InlineData("boolean('')", "false")]
    [InlineData("boolean('false')", "true")]
    [InlineData("boolean(c)", "true")]
    [InlineData("boolean(x)", "false")]
    [InlineData("boolean(x | c)", "true")]
    [InlineData("boolean(/)", "true")]
    [InlineData("not(false())", "true")]
    [InlineData("false() or true()", "true")]
    [InlineData("true() and x", "false")]
    [InlineData("true() or false() and false()", "true")]
    [InlineData("1 = 1 = 1", "true")]
    [InlineData("3 > 2 > 1", "false")]
    [InlineData("1 < 2 = true()", "true")]
    [InlineData("'1' = 1", "true")]
    [InlineData("'a' = 'a'", "true")]
    [InlineData("'a' != 'a'", "false")]
    [InlineData("'a' = true()", "true")]
    [InlineData("0 div 0 = 0 div 0", "false")]
    [InlineData("0 div 0 != 0 div 0", "true")]
    [InlineData("'2' < '10'", "true")]
    [InlineData("'a' < 'b'", "false")]
    [InlineData("c = 2", "true")]
    [InlineData("c != 2", "true")]
    [InlineData("c = '2'", "true")]
    [InlineData("2 = c", "true")]
    [InlineData("c > 2", "false")]
    [InlineData("c >= 2", "true")]
    [InlineData("2 <= c", "true")]
    [InlineData("1 < c", "true")]
    [InlineData("c < 1", "false")]
    [InlineData("c = //c", "true")]
    [InlineData("c[1] != //c[. = 1]", "false")]
    [InlineData("c != c", "true")]
    [InlineData("c < //c", "true")]
    [InlineData("//c < c[1]", "false")]
    [InlineData("x = x", "false")]
    [InlineData("x != x", "false")]
    [InlineData("x = false()", "true")]
    [InlineData("false() = c", "false")]
    [InlineData("c = true()", "true")]
    [InlineData("x < 1", "false")]
    [InlineData("x < true()", "true")]
    [InlineData("@p:c = 'C'", "true")]
    [InlineData("@p:c != 'C'", "false")]
    [InlineData("@p:x != 'C'", "false")]
    [InlineData("@p:x = ''", "false")]
    [InlineData("@p:c = true()", "true")]
    [InlineData("not(@p:x = true())", "true")]
    [InlineData("@id = c[2]", "true")]
    [InlineData("@p:c != 1", "true")]
    [InlineData("@id * 2", "4")]
    [InlineData("lang('en')", "false")]
    [InlineData("count(//*[lang('EN-us')])", "3")]
    [InlineData("div div div", "NaN")]
    [InlineData("count(* | */*)", "2")]
    [InlineData("4*2", "8")]
    [InlineData("* * *", "1")]
    [InlineData("count(or | and | mod)", "0")]
    [InlineData("count(text | comment | position)", "0")]
    public void ValuesAreCalculated(string expression, string expectedText)
    {
        var context = ParseXml(Sample).DocumentElement!.FirstElementChild!;
        var result = XPathExpression.Parse(expression, context.LookupNamespace).Evaluate(context);
        Assert.Equal(expectedText, result.ConvertToText());
        switch (result.Kind)
        {
            case XPathResultKind.Boolean:
                Assert.Equal(expectedText is "true", result.ConvertToBoolean());
                break;
            case XPathResultKind.Number:
                Assert.Equal(double.Parse(expectedText, CultureInfo.InvariantCulture), result.ConvertToNumber());
                break;
            case XPathResultKind.Text:
                Assert.Equal(expectedText is not "", result.ConvertToBoolean());
                break;
            case XPathResultKind.Nodes:
                throw new ArgumentOutOfRangeException(nameof(expression), expression, "This test is for values.");
            default:
                throw new ArgumentOutOfRangeException(nameof(expression), result.Kind, "The kind is unknown.");
        }

        Assert.Empty(result.Nodes);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("/ /")]
    [InlineData("//")]
    [InlineData("a/")]
    [InlineData("a//")]
    [InlineData("a b")]
    [InlineData("a:")]
    [InlineData(":a")]
    [InlineData("xml :a")]
    [InlineData("xml: a")]
    [InlineData("a[")]
    [InlineData("a[]")]
    [InlineData("a[1")]
    [InlineData("a]")]
    [InlineData("(a")]
    [InlineData("a)")]
    [InlineData("()")]
    [InlineData(".[1]")]
    [InlineData("..[1]")]
    [InlineData("...")]
    [InlineData("1 +")]
    [InlineData("+ 1")]
    [InlineData("1 2")]
    [InlineData("1.2.3")]
    [InlineData("1 div-1")]
    [InlineData("1 = = 1")]
    [InlineData("1 == 1")]
    [InlineData("1 !1")]
    [InlineData("a or")]
    [InlineData("a orb")]
    [InlineData("a AND b")]
    [InlineData("'a")]
    [InlineData("\"a'")]
    [InlineData("$a")]
    [InlineData("any[$any]")]
    [InlineData("@@a")]
    [InlineData("@")]
    [InlineData("@.")]
    [InlineData("child::")]
    [InlineData("child::.")]
    [InlineData("child::child::a")]
    [InlineData("sibling::a")]
    [InlineData("text('a')")]
    [InlineData("processing-instruction(a)")]
    [InlineData("node(")]
    [InlineData("unknown()")]
    [InlineData("a:unknown()")]
    [InlineData("true(1)")]
    [InlineData("not()")]
    [InlineData("concat('a')")]
    [InlineData("contains('a')")]
    [InlineData("substring('a', 1, 2, 3)")]
    [InlineData("concat('a',)")]
    [InlineData("concat(,'a')")]
    [InlineData("count('a')")]
    [InlineData("count(1)")]
    [InlineData("sum(true())")]
    [InlineData("name('a')")]
    [InlineData("'a' | b")]
    [InlineData("a | 1")]
    [InlineData("(1)[1]")]
    [InlineData("'a'/b")]
    [InlineData("string(a)/b")]
    [InlineData("a | -b")]
    [InlineData("#")]
    [InlineData("a, b")]
    [InlineData(" \u2019xyz\u2019 ")]
    [InlineData("\u000B\u000C .")]
    [InlineData("\u000E\u000F .")]
    [InlineData("\u3000 .")]
    [InlineData("\u2029 .")]
    public void WrongExpressionsAreErrors(string expression)
    {
        CheckError(DomErrorKind.Syntax, expression);
    }

    [Fact]
    public void PrefixesComeFromTheCaller()
    {
        CheckError(DomErrorKind.Namespace, "//x:a");
        Assert.Throws<DomException>(() => XPathExpression.Parse("//x:a", _ => null));

        // Each prefix is searched every time, and an empty URI stands for elements outside of every
        // namespace.
        var calls = new StringBuilder();
        var expression = XPathExpression.Parse("//x:a | //x:b | //y:*", prefix =>
        {
            calls.Append(prefix);
            return "";
        });
        Assert.Equal("xxy", calls.ToString());
        Assert.Single(expression.FindNodes(ParseXml("<a xmlns:q='urn:q'><q:b/></a>")));
        Assert.Single(XPathExpression.Parse("//@xml:lang").FindNodes(ParseXml(Sample)));
        Assert.Equal("//x:a | //x:b | //y:*", expression.ToString());
    }

    // From the Web Platform Tests, domxpath/text-html-attributes.html and
    // domxpath/text-html-elements.html.
    [Theory]
    [InlineData("//div", "log b1")]
    [InlineData("//h:div", "log b1")]
    [InlineData("//h:div/span", "s")]
    [InlineData("//DiV", "log b1")]
    [InlineData("//h:DiV", "log b1")]
    [InlineData("//path", "")]
    [InlineData("//s:path", "a b")]
    [InlineData("//s:PatH", "")]
    [InlineData("//d\u00D8dd", "d")]
    [InlineData("//d\u00F8dd", "")]
    [InlineData("//D\u00D8DD", "d")]
    [InlineData("//div[@id='log']", "log")]
    [InlineData("//div[@Id='log']", "log")]
    [InlineData("//*[@id]", "log s b1 d a b")]
    [InlineData("//*[@Id]", "log s b1 d")]
    [InlineData("//*[@non\u00C4sciiattribute]", "log")]
    [InlineData("//*[@non\u00E4sciiattribute]", "")]
    [InlineData("//*[@non\u00C4sciiAttribute]", "log")]
    [InlineData("//s:path[@Id]", "")]
    [InlineData("//*[@refX]", "a")]
    [InlineData("//*[@Refx]", "")]
    [InlineData("//*[@refx]", "")]
    [InlineData("//*[@non\u00C4scii]", "b")]
    [InlineData("//*[@non\u00E4scii]", "")]
    [InlineData("//*[@xmlns]", "")]
    [InlineData("//*[@x:href]", "b")]
    [InlineData("//S:path", null)]
    public void NamesFollowTheRulesOfHtml(string expression, string? expectedIds)
    {
        const string Markup = "<div id=\"log\" non\u00C4sciiAttribute><span id=s></span></div><div id=b1></div><d\u00D8dd id=d></d\u00D8dd>"
            + "<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\"><path id=\"a\" refx /><path id=\"b\" non\u00C4scii xlink:href /></svg>";
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(Markup, CancellationToken.None).Document;
        if (expectedIds is null)
        {
            Assert.Throws<DomException>(() => XPathExpression.Parse(expression, FindNamespace));
            return;
        }

        var nodes = XPathExpression.Parse(expression, FindNamespace).FindNodes(document);
        Assert.Equal(expectedIds, string.Join(' ', nodes.Select(node => ((Element)node).Id)));
    }

    // From the Web Platform Tests, domxpath/expression-different-document.tentative.html.
    [Fact]
    public void TheDocumentOfTheNodeDecidesAboutTheRules()
    {
        var expression = XPathExpression.Parse("//html");
        var page = new HtmlParser(new HtmlParserOptions()).ParseDocument("", CancellationToken.None).Document;
        Assert.Same(page.DocumentElement, Assert.Single(expression.FindNodes(page)));
        Assert.Empty(expression.FindNodes(ParseXml($"<html xmlns='{Xhtml}'/>")));
        Assert.Single(expression.FindNodes(ParseXml("<html/>")));

        // An element outside of every namespace is not a part of HTML.
        page.DocumentElement!.AppendChild(page.CreateElementWithNamespace(null, "html"));
        Assert.Single(expression.FindNodes(page));
    }

    [Fact]
    public void EveryTreeHasARootOfItsOwn()
    {
        var expression = XPathExpression.Parse("//span");
        var page = new Document();
        var host = page.CreateElement("div");
        host.InnerHtml = "<span>1</span>";
        var span = host.FirstElementChild!;
        Assert.Same(span, Assert.Single(expression.FindNodes(span)));
        Assert.Empty(XPathExpression.Parse("/div").FindNodes(span));
        Assert.Same(host, Assert.Single(XPathExpression.Parse("/self::div").FindNodes(span)));

        var shadowRoot = host.AttachShadow(new ShadowRootOptions(ShadowRootMode.Open));
        shadowRoot.InnerHtml = "<span id=x>2</span><span id=x>3</span>";
        Assert.Equal(2, expression.FindNodes(shadowRoot.FirstChild!).Length);
        Assert.Equal("2", XPathExpression.Parse("string(id('x'))").Evaluate(shadowRoot.LastChild!).ConvertToText());
        Assert.Equal("23", XPathExpression.Parse("string(/)").Evaluate(shadowRoot.LastChild!).ConvertToText());

        var fragment = page.CreateFragment();
        fragment.InnerHtml = "<span>4</span>";
        Assert.Single(expression.FindNodes(fragment));
    }

    // From the Web Platform Tests, domxpath/xpath-evaluate-crash.html.
    [Theory]
    [InlineData("..")]
    [InlineData("parent")]
    [InlineData("ancestor::*")]
    [InlineData("ancestor-or-self::*")]
    [InlineData("following::*")]
    [InlineData("preceding::*")]
    [InlineData("/..")]
    public void AnAttributeWithoutAnElementIsATreeOfItsOwn(string expression)
    {
        var attribute = new Document().CreateAttribute("foo");
        Assert.Empty(XPathExpression.Parse(expression).FindNodes(attribute));
        Assert.Same(attribute, Assert.Single(XPathExpression.Parse("/").FindNodes(attribute)));
    }

    [Fact]
    public void ADoctypeIsNotAPartOfTheTree()
    {
        var document = ParseXml("<!DOCTYPE a><a/>");
        Assert.Equal(["a"], XPathExpression.Parse("/node()").FindNodes(document).Select(node => node.NodeName));
        var error = Assert.Throws<DomException>(() => XPathExpression.Parse(".").Evaluate(document.DocumentType!));
        Assert.Equal(DomErrorKind.NotSupported, error.Kind);
    }

    [Fact]
    public void OnlyListsOfNodesHaveNodes()
    {
        var document = ParseXml("<a/>");
        var expression = XPathExpression.Parse("1");
        Assert.Throws<DomException>(() => expression.FindNodes(document));
        Assert.Throws<DomException>(() => expression.FindFirstNode(document));
    }

    [Fact]
    public void AResultDoesNotFollowTheTree()
    {
        var document = ParseXml(Sample);
        var result = XPathExpression.Parse("//c").Evaluate(document);
        result.Nodes[0].Remove();
        Assert.Equal(4, result.Nodes.Length);
        Assert.Equal(3, XPathExpression.Parse("//c").FindNodes(document).Length);
    }

    // A search with a condition on an attribute must not fill the memory with nodes for all
    // attributes.
    [Fact]
    public void ConditionsDoNotCreateAttributeNodes()
    {
        var element = ParseXml("<a b='1'/>").DocumentElement!;
        foreach (var condition in new[] { "@b", "@b = '1'", "@b > 0", "contains(@b, '1')", "string-length(@b)", "not(@b = 2)", "@b + 0", "@b = true()" })
        {
            Assert.Single(XPathExpression.Parse($"/a[{condition}]").FindNodes(element));
        }

        Assert.False(element.HasAttributeNodes);
        Assert.Single(XPathExpression.Parse("/a/@b").FindNodes(element));
        Assert.True(element.HasAttributeNodes);
    }

    [Fact]
    public void LargeTreesAndExpressionsArePossible()
    {
        const int Count = 20_000;
        var markup = new StringBuilder("<r>");
        for (var i = 0; i < Count; i++)
        {
            markup.Append("<a><b/><a><b/></a></a>");
        }

        var document = ParseXml(markup.Append("</r>").ToString());
        Assert.Equal(2 * Count, XPathExpression.Parse("//a/b").FindNodes(document).Length);
        Assert.Equal(2 * Count, XPathExpression.Parse("//b/..").FindNodes(document).Length);
        Assert.Equal(Count, XPathExpression.Parse("/r/a/a/ancestor::a").FindNodes(document).Length);
        Assert.Equal(2 * Count, XPathExpression.Parse("//a[b]").FindNodes(document).Length);
        Assert.True(XPathExpression.Parse("//a = //b").Evaluate(document).ConvertToBoolean());

        // The number of operators does not matter, but the number of parentheses inside of each
        // other does.
        var sum = string.Join('+', Enumerable.Repeat("1", Count));
        Assert.Equal(Count, XPathExpression.Parse(sum).Evaluate(document).ConvertToNumber());
        Assert.Equal(1, XPathExpression.Parse($"{new string('-', Count)}1").Evaluate(document).ConvertToNumber());
        Assert.Single(XPathExpression.Parse(string.Join('|', Enumerable.Repeat("r", Count))).FindNodes(document));
        Assert.Equal(1, XPathExpression.Parse($"{new string('(', 150)}1{new string(')', 150)}").Evaluate(document).ConvertToNumber());
        CheckError(DomErrorKind.Syntax, $"{new string('(', Count)}1{new string(')', Count)}");
        CheckError(DomErrorKind.Syntax, string.Concat(Enumerable.Repeat("a[", Count)));
    }

    [Fact]
    public void TheDepthOfAnExpressionIsConfigurable()
    {
        const string Expression = "((1))";
        Assert.Equal(Expression, XPathExpression.Parse(Expression, null, 3).Text);
        Assert.Throws<DomException>(() => XPathExpression.Parse(Expression, null, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => XPathExpression.Parse(Expression, null, 0));
    }

    // From the Web Platform Tests, domxpath/xml_xpath_runner.html.
    [Fact]
    public void ThePublishedExpressionsFindTheirElements()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "TestData", "XPath", "xml_xpath_tests.xml");
        var tests = ParseXml(File.ReadAllText(path)).DocumentElement!.ChildElements;
        var count = 0;
        foreach (var test in tests)
        {
            var expression = FindChild(test, "xpath").TextContent!;
            var expected = FindChild(test, "result");
            var tree = FindChild(test, "tree").FirstElementChild!;
            var document = test.Document.Implementation.CreateDocument(null, null);
            document.AppendChild(document.AdoptNode(tree));
            var node = Assert.Single(XPathExpression.Parse(expression, tree.LookupNamespace).FindNodes(tree));
            var uri = FindChild(expected, "namespace").TextContent is { Length: > 0 } text
                ? text
                : null;
            var elements = document.FindElementsByTagNameWithNamespace(uri, FindChild(expected, "localname").TextContent!);
            var index = int.Parse(FindChild(expected, "nth").TextContent!, CultureInfo.InvariantCulture);
            Assert.Same(elements[index], node);
            count++;
        }

        Assert.Equal(1024, count);
    }

    private static Element FindChild(Element parent, string name)
    {
        return parent.ChildElements.First(child => child.Name.LocalName == name);
    }

    private static void CheckError(DomErrorKind kind, string expression)
    {
        Assert.Equal(kind, Assert.Throws<DomException>(() => XPathExpression.Parse(expression)).Kind);
    }

    private static string? FindNamespace(string prefix)
    {
        return prefix switch
        {
            "h" => Xhtml,
            "s" => NamespaceUris.Svg,
            "x" => NamespaceUris.XLink,
            _ => null,
        };
    }

    private static string Describe(Node node)
    {
        return node is Element element
            ? element.Id ?? ""
            : node.NodeName;
    }

    private static Document ParseXml(string markup)
    {
        var parser = new XmlParser(new XmlParserOptions());
        var result = parser.ParseDocument(markup, Document.XmlContentType, CancellationToken.None);
        Assert.Null(result.Error);
        return result.Document;
    }
}
