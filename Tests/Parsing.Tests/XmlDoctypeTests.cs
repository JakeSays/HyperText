using System.Text;
using System.Threading;
using HyperText.Dom;
using Xunit;

namespace HyperText.Parsing.Tests;

// The declarations inside of a doctype: entities, default values of attributes, and those that do
// not change the tree.
public sealed class XmlDoctypeTests
{
    private const string XhtmlDoctype = "<!DOCTYPE a PUBLIC \"-//W3C//DTD XHTML 1.0 Strict//EN\" \"\">";

    private readonly XmlParser _parser = new(new XmlParserOptions());

    [Theory]
    [InlineData("<!ENTITY x 'y'>", "&x;&x;", "yy")]
    [InlineData("<!ENTITY x 'y'><!ENTITY x 'z'>", "&x;", "y")]
    [InlineData("<!ENTITY x '1<b c=\"&y;\">&y;</b>2'><!ENTITY y '3'>", "&x;", "1<b c=\"3\">3</b>2")]
    [InlineData("<!ENTITY x ''>", "1&x;2", "12")]
    [InlineData("<!ENTITY x '&#38;#60;'>", "&x;", "&lt;")]
    [InlineData("<!ENTITY x '&#38;lt;b/>'>", "&x;", "&lt;b/&gt;")]
    [InlineData("<!ENTITY x '&#60;b/>'>", "&x;", "<b/>")]
    [InlineData("<!ENTITY x '<![CDATA[&lt;]]><!--1--><?b 2?>'>", "&x;", "<![CDATA[&lt;]]><!--1--><?b 2?>")]
    [InlineData("<!ENTITY x '\"'>", "<b c='&x;'/>", "<b c=\"&quot;\"/>")]
    [InlineData("<!ENTITY x '1\n2&#10;3&#38;#10;4'>", "<b c='&x;'/>", "<b c=\"1 2 3&#10;4\"/>")]
    [InlineData("<!ENTITY lt '&#38;#60;'><!ENTITY amp 'x'>", "&lt;&amp;", "&lt;&amp;")]
    [InlineData("<!ENTITY % d '<!ENTITY x \"1\">'>%d;<!ENTITY y '2'>", "&x;&y;", "12")]
    [InlineData("<!ENTITY % d '&#60;!ENTITY x \"1\">'> %d; ", "&x;", "1")]
    [InlineData("<!ENTITY % d ''>%d;%d;<!ENTITY x '1'>", "&x;", "1")]
    [InlineData("<!ENTITY x SYSTEM 'x.xml'>", "1&x;2", "12")]
    [InlineData("<!ENTITY x PUBLIC 'x' 'x.xml'>", "1&x;2", "12")]
    public void EntitiesAreReplaced(string declarations, string content, string expectedContent)
    {
        var root = ParseValid($"<!DOCTYPE a [{declarations}]><a>{content}</a>").DocumentElement!;
        Assert.Equal(expectedContent, XmlSerializer.SerializeContent(root));
        TreeCheck.Run(root);
    }

    [Theory]
    [InlineData("<!ENTITY x '&x;'>", "&x;")]
    [InlineData("<!ENTITY x '&y;'><!ENTITY y '1&x;'>", "&x;")]
    [InlineData("<!ENTITY x '&y;'><!ENTITY y '1&x;'>", "<b c='&x;'/>")]
    [InlineData("<!ENTITY x '<b>'>", "&x;</b>")]
    [InlineData("<!ENTITY x '</b>'>", "<b>&x;")]
    [InlineData("<!ENTITY x '</b><b>'>", "<b>&x;</b>")]
    [InlineData("<!ENTITY x '&#60;'>", "&x;")]
    [InlineData("<!ENTITY x '<b/>'>", "<b c='&x;'/>")]
    [InlineData("<!ENTITY x '&#38;'>", "&x;")]
    [InlineData("<!ENTITY x SYSTEM 'x.xml'>", "<b c='&x;'/>")]
    [InlineData("<!ENTITY x SYSTEM 'x.gif' NDATA gif>", "&x;")]
    [InlineData("<!ENTITY x '&y;'>", "&x;")]
    [InlineData("<!ENTITY x '&y'>", "")]
    [InlineData("<!ENTITY x '&'>", "")]
    [InlineData("<!ENTITY x '%y;'>", "")]
    [InlineData("<!ENTITY x '%'>", "")]
    [InlineData("<!ENTITY x>", "")]
    [InlineData("<!ENTITY x 'y>", "")]
    [InlineData("<!ENTITY x 'y' z>", "")]
    [InlineData("<!ENTITY 'y'>", "")]
    [InlineData("<!ENTITYx 'y'>", "")]
    [InlineData("<!ENTITY %x 'y'>", "")]
    [InlineData("<!ENTITY x PUBLIC 'y'>", "")]
    [InlineData("<!ENTITY x PUBLIC '\u00E4' 'y'>", "")]
    [InlineData("<!ENTITY % x SYSTEM 'y' NDATA z>", "")]
    [InlineData("<!ENTITY % x '%x;'>", "")]
    [InlineData("<!ENTITY % x '&#37;x;'>%x;", "")]
    [InlineData("<!ENTITY % x 'y'>%x;", "")]
    [InlineData("<!ENTITY % x '<!ENTITY'>%x; y 'z'>", "")]
    [InlineData("% x;", "")]
    [InlineData("<b/>", "")]
    [InlineData("text", "")]
    [InlineData("<![INCLUDE[]]>", "")]
    [InlineData("<!ELEMENT>", "")]
    [InlineData("<!ELEMENT a>", "")]
    [InlineData("<!ELEMENT a ()>", "")]
    [InlineData("<!ELEMENT a (b,c|d)>", "")]
    [InlineData("<!ELEMENT a (b,(c)>", "")]
    [InlineData("<!ELEMENT a (b c)>", "")]
    [InlineData("<!ELEMENT a (b ?)>", "")]
    [InlineData("<!ELEMENT a (#PCDATA|b)>", "")]
    [InlineData("<!ELEMENT a (#PCDATA,b)*>", "")]
    [InlineData("<!ELEMENT a (b|#PCDATA)*>", "")]
    [InlineData("<!ELEMENT a empty>", "")]
    [InlineData("<!ATTLIST>", "")]
    [InlineData("<!ATTLIST a b>", "")]
    [InlineData("<!ATTLIST a b CDATA>", "")]
    [InlineData("<!ATTLIST a b cdata #IMPLIED>", "")]
    [InlineData("<!ATTLIST a b CDATA #FIXED>", "")]
    [InlineData("<!ATTLIST a b CDATA '<'>", "")]
    [InlineData("<!ATTLIST a b CDATA '&x;'><!ENTITY x '1'>", "")]
    [InlineData("<!ATTLIST a b () '1'>", "")]
    [InlineData("<!ATTLIST a b (c,d) '1'>", "")]
    [InlineData("<!ATTLIST a b NOTATION (1) '1'>", "")]
    [InlineData("<!ATTLIST a b CDATA '1'c CDATA '2'>", "")]
    [InlineData("<!NOTATION a>", "")]
    [InlineData("<!NOTATION a 'b'>", "")]
    [InlineData("<!NOTATION a SYSTEM>", "")]
    public void WrongDeclarationsAndUsesAreErrors(string declarations, string content)
    {
        var result = Parse($"<!DOCTYPE a [{declarations}]><a>{content}</a>");
        Assert.Equal(XmlParseOutcome.Invalid, result.Outcome);
        Assert.NotNull(result.Error);
        TreeCheck.Run(result.Document);
    }

    [Theory]
    [InlineData("<!DOCTYPE a [ <!ENTITY x \"y\"> ]>")]
    [InlineData("<!DOCTYPE a[]>")]
    [InlineData("<!DOCTYPE a [ <!-- ' --> <?b '?> ] >")]
    [InlineData("<!DOCTYPE a [<!ELEMENT a EMPTY><!ELEMENT b ANY><!ELEMENT c (#PCDATA)><!ELEMENT c ( #PCDATA )*><!ELEMENT d (#PCDATA|b | c)*>]>")]
    [InlineData("<!DOCTYPE a [<!ELEMENT a (b)><!ELEMENT a ( b? , c+, (d|e)*, ((f)) )? >]>")]
    [InlineData("<!DOCTYPE a [<!ATTLIST b><!ATTLIST b c CDATA #REQUIRED d ID #IMPLIED e (1|2)#IMPLIED>]>", false)]
    [InlineData("<!DOCTYPE a [<!NOTATION b SYSTEM 'c'><!NOTATION b PUBLIC 'c'><!NOTATION b PUBLIC 'c' 'd' >]>")]
    public void DeclarationsDoNotBelongToTheTree(string doctype, bool isValid = true)
    {
        var result = Parse($"{doctype}<a>1</a>");
        Assert.Equal(isValid, result.Outcome is XmlParseOutcome.Complete);
        var documentType = result.Document.DocumentType!;
        Assert.Equal(("a", "", ""), (documentType.Name, documentType.PublicId, documentType.SystemId));
        if (isValid)
        {
            Assert.Equal("<!DOCTYPE a><a>1</a>", XmlSerializer.Serialize(result.Document));
        }
    }

    // From the Web Platform Tests, xml/attlist-defaults.html.
    [Theory]
    [InlineData("<!ATTLIST v a CDATA \"X\">", "<v/>", "X")]
    [InlineData("<!ATTLIST v a CDATA #FIXED \"fixed_val\">", "<v/>", "fixed_val")]
    [InlineData("<!ATTLIST v a CDATA \"default_val\">", "<v a=\"explicit_val\"/>", "explicit_val")]
    [InlineData("<!ENTITY myent \"expanded\"><!ATTLIST v a CDATA \"&myent; &#65; &amp; &lt;\">", "<v/>", "expanded A & <")]
    [InlineData("<!ATTLIST v a (foo | bar) \"foo\">", "<v/>", "foo")]
    [InlineData("<!ATTLIST v a (read | write | admin) #FIXED \"read\">", "<v/>", "read")]
    [InlineData("<!ATTLIST v a (foo | bar) \"foo\">", "<v a=\"bar\"/>", "bar")]
    [InlineData("<!ATTLIST v a (1 | 2 | 3 | high | low) \"1\">", "<v/>", "1")]
    [InlineData("<!ATTLIST v a (  yes  |  no  ) \"no\">", "<v/>", "no")]
    [InlineData("<!NOTATION png SYSTEM \"image/png\"><!ATTLIST v a NOTATION (png | jpg) \"png\">", "<v/>", "png")]
    [InlineData("<!NOTATION vrml PUBLIC \"VRML 97\"><!ATTLIST v a NOTATION (vrml) \"vrml\">", "<v/>", "vrml")]
    [InlineData("<!ATTLIST v a NOTATION (typeA | typeB) \"typeA\">", "<v/>", "typeA")]
    [InlineData("<!ATTLIST v a NMTOKEN \"CODE_123\">", "<v/>", "CODE_123")]
    [InlineData("<!ATTLIST v a NMTOKENS \"btn primary large\">", "<v/>", "btn primary large")]
    [InlineData("<!ATTLIST v a IDREF \"root_id\">", "<v/>", "root_id")]
    [InlineData("<!ATTLIST v a IDREFS \"id1 id2 id3\">", "<v/>", "id1 id2 id3")]
    [InlineData("<!ENTITY d SYSTEM \"doc.txt\" NDATA txt><!ATTLIST v a ENTITY \"d\">", "<v/>", "d")]
    [InlineData("<!ATTLIST v a ENTITIES \"doc1 doc2\">", "<v/>", "doc1 doc2")]
    [InlineData("<!ATTLIST v a (first | second) \"first\"><!ATTLIST v a (other | third)  \"other\">", "<v/>", "first")]
    [InlineData("<!ATTLIST v b CDATA '1' a CDATA '2'>", "<v/>", "2")]
    [InlineData("<!ATTLIST w a CDATA '1'><!ATTLIST v a CDATA '2'>", "<v/>", "2")]
    [InlineData("<!ATTLIST v a CDATA #IMPLIED>", "<v/>", null)]
    [InlineData("<!ATTLIST v a NMTOKENS #IMPLIED>", "<v a=' 1  2&#32; '/>", "1 2")]
    [InlineData("<!ATTLIST v a NMTOKENS '\t1 \n 2 '>", "<v/>", "1 2")]
    [InlineData("<!ATTLIST v a CDATA #IMPLIED>", "<v a=' 1  2 '/>", " 1  2 ")]
    public void DefaultValuesOfAttributesAreApplied(string declarations, string content, string? expectedValue)
    {
        var root = ParseValid($"<!DOCTYPE r [{declarations}]><r>{content}</r>").DocumentElement!;
        Assert.Equal(expectedValue, root.FirstElementChild!.GetAttribute("a"));
    }

    [Fact]
    public void ADefaultValueCanDeclareANamespace()
    {
        var root = ParseValid("<!DOCTYPE a [<!ATTLIST a xmlns CDATA 'urn:1' xmlns:p CDATA #FIXED 'urn:2' p:q CDATA '3'>]><a><p:b/></a>").DocumentElement!;
        const string ExpectedTree = """
            | <{urn:2} b>
            """;
        Assert.Equal("urn:1", root.Name.NamespaceUri);
        Assert.Equal("3", root.GetAttributeWithNamespace("urn:2", "q"));
        Assert.Equal(ExpectedTree, TreeLog.Describe(root));
    }

    // Browsers know the entities of HTML for the doctypes of XHTML, because they do not load the
    // files.
    [Theory]
    [InlineData(XhtmlDoctype, "&nbsp;&auml;&hearts;", "\u00A0\u00E4\u2665")]
    [InlineData(XhtmlDoctype, "&lt;&apos;", "<'")]
    [InlineData(XhtmlDoctype, "&NotEqualTilde;", "\u2242\u0338")]
    [InlineData("<!DOCTYPE a PUBLIC ' -//W3C//DTD\nXHTML  1.1//EN ' ''>", "&nbsp;", "")]
    [InlineData("<!DOCTYPE a PUBLIC '-//W3C//DTD MathML 2.0//EN' '' [<!ENTITY nbsp 'own'>]>", "&nbsp;&shy;", "own\u00AD")]
    public void XhtmlHasTheEntitiesOfHtml(string doctype, string content, string expectedText)
    {
        var document = Parse($"{doctype}<a>{content}</a>").Document;
        Assert.Equal(expectedText, document.DocumentElement!.TextContent);
    }

    // The declaration could be in a file that is never loaded.
    [Theory]
    [InlineData("<!DOCTYPE a SYSTEM 'x'>", true)]
    [InlineData("<?xml version='1.0' standalone='no'?><!DOCTYPE a SYSTEM 'x'>", true)]
    [InlineData("<?xml version='1.0' standalone='yes'?><!DOCTYPE a SYSTEM 'x'>", false)]
    [InlineData("<!DOCTYPE a [%x;]>", true)]
    [InlineData("<?xml version='1.0' standalone='yes'?><!DOCTYPE a [%x;]>", false)]
    [InlineData("<!DOCTYPE a [<!ENTITY % x SYSTEM 'x'>%x;<!ENTITY nbsp '1'>]>", true)]
    [InlineData("<!DOCTYPE a [<!ENTITY nbs '1'>]>", false)]
    [InlineData("<!DOCTYPE a>", false)]
    [InlineData("", false)]
    public void AnUnknownEntityIsNotAlwaysAnError(string doctype, bool isPossible)
    {
        var result = Parse($"{doctype}<a>1&nbsp;<b c='2&nbsp;'/></a>");
        Assert.Equal(isPossible, result.Error is null);
        Assert.Equal(isPossible, result.Outcome is XmlParseOutcome.Complete);
        if (isPossible)
        {
            Assert.Equal("<a>1<b c=\"2\"/></a>", XmlSerializer.Serialize(result.Document.DocumentElement!));
        }
    }

    [Theory]
    [InlineData("&e9;")]
    [InlineData("<b c='&e9;'/>")]
    public void EntitiesInsideOfEachOtherReachTheLimit(string content)
    {
        var markup = new StringBuilder("<!DOCTYPE a [<!ENTITY e0 'ha'>");
        for (var i = 1; i < 10; i++)
        {
            markup.Append($"<!ENTITY e{i} '");
            for (var j = 0; j < 10; j++)
            {
                markup.Append($"&e{i - 1};");
            }

            markup.Append("'>");
        }

        markup.Append("]><a>").Append(content).Append("</a>");
        var result = Parse(markup.ToString());
        Assert.Equal(XmlParseOutcome.EntityLimitReached, result.Outcome);

        var parser = new XmlParser(new XmlParserOptions(1000, 0, false));
        var emptyResult = parser.ParseDocument("<!DOCTYPE a [<!ENTITY x '1'>]><a>&lt;&x;</a>", Document.XmlContentType, CancellationToken.None);
        Assert.Equal(XmlParseOutcome.EntityLimitReached, emptyResult.Outcome);
        Assert.Equal("<", emptyResult.Document.DocumentElement!.TextContent);
    }

    [Fact]
    public void DeeplyNestedDeclarationsDoNotOverflowTheStack()
    {
        const int Depth = 50_000;
        var markup = new StringBuilder("<!DOCTYPE a [<!ELEMENT a ");
        markup.Append('(', Depth).Append('b').Append(')', Depth).Append('>');
        for (var i = 0; i < Depth; i++)
        {
            markup.Append($"<!ENTITY e{i} '&e{i + 1};'>");
        }

        markup.Append($"<!ENTITY e{Depth} '1'>]><a b='&e0;'>&e0;</a>");
        var root = ParseValid(markup.ToString()).DocumentElement!;
        Assert.Equal("1", root.TextContent);
        Assert.Equal("1", root.GetAttribute("b"));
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
