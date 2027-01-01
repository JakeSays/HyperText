using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Parsing;
using HyperText.Utilities.Formatting;
using Xunit;

namespace HyperText.Utilities.Tests.Formatting;

public sealed class SourceFormatterTests
{
    // Pieces that lead to unfinished tags, missing end tags and texts in unusual places
    private static readonly string[] Pieces =
    [
        "<p>", "</p>", "<b>", "</b>", "<table><tr><td>", "</td></tr></table>", "<br>", "<img src=\"a b\">", "<a\nhref=x>", "</a>", "<style>",
        "a { color: red; b: \"}\" }", "@media x { a { b: c } }", "}", "{", ";", "/* x", "*/", "</style>", "<script>", "if (a < b)\n  c();", "</script>",
        "<pre>", "</pre>", "<textarea>", "</textarea>", "<!--", "-->", "<!DOCTYPE html>", "<svg/>", "<x:y>", "</x:y>", "<![CDATA[", "]]>", "<", "&amp;",
        "text", " ", "\n", "\r\n", "\t", "<a title=\"x\n  y\"\n b='1\r\n2' c=d\n>", "<img\nalt= \"a  b\" / x>", "<p\nid= x\ttitle = 'q  \"r'/>", "<b a=\"",
    ];

    [Theory]
    [InlineData("", "")]
    [InlineData("a  b\n c", "a b c")]
    [InlineData("<p>a</p><p>b</p>", "<p>a</p>\n<p>b</p>\n")]
    [InlineData("<div><p>a <b>b</b></p></div>", "<div>\n  <p>a <b>b</b></p>\n</div>\n")]
    [InlineData("<p>a<br>b</p>", "<p>\n  a<br>\n  b\n</p>\n")]
    [InlineData("<ul><li>a<li>b</ul>", "<ul>\n  <li>a\n  <li>b\n</ul>\n")]
    [InlineData("<hr><p>x", "<hr>\n<p>x")]
    [InlineData("x</p>y", "x\n</p>\ny")]
    [InlineData("<p\n  a=1\n  b=2>x</p>", "<p a=1 b=2>x</p>\n")]
    [InlineData("<!--a--><p>b</p>", "<!--a-->\n<p>b</p>\n")]
    [InlineData("<!DOCTYPE html><html><body>x</body></html>", "<!DOCTYPE html>\n<html>\n  <body>x</body>\n</html>\n")]
    public void BlocksHaveOwnLines(string source, string expected)
    {
        Assert.Equal(expected, SourceFormatter.FormatHtml(source));
    }

    // A link is a part of a line, unless it contains blocks itself.
    [Theory]
    [InlineData("<p>a <a href=x>b</a></p>", "<p>a <a href=x>b</a></p>\n")]
    [InlineData("<a href=x><table><tr><td>b</td></tr></table></a>", "<a href=x>\n  <table>\n    <tr>\n      <td>b</td>\n    </tr>\n  </table>\n</a>\n")]
    public void LinkCanBeBlock(string source, string expected)
    {
        Assert.Equal(expected, SourceFormatter.FormatHtml(source));
    }

    [Theory]
    [InlineData("<div><pre>a\n   b\n</pre></div>", "<div>\n  <pre>a\n   b\n</pre>\n</div>\n")]
    [InlineData("<textarea>  a\r\n b</textarea>", "<textarea>  a\r\n b</textarea>\n")]
    [InlineData("<pre> <b> a </b> ", "<pre> <b> a </b> ")]
    public void PreformattedTextDoesNotChange(string source, string expected)
    {
        Assert.Equal(expected, SourceFormatter.FormatHtml(source));
    }

    [Fact]
    public void StyleSheetInHtmlIsFormatted()
    {
        const string Expected = """
            <style>
              a, b {
                color: red;
                margin: 0
              }
              @media print {
                a {
                  color: black
                }
              }
            </style>

            """;
        Assert.Equal(Expected, SourceFormatter.FormatHtml("<style>a, b{color:red;margin:0}@media print{a{color:black}}</style>"));
    }

    // The lines keep their indentation in relation to each other.
    [Fact]
    public void ScriptOnlyMoves()
    {
        const string Source = "<div><script>\n        if (a < b)\n            c();\n\n        d();\n</script></div>";
        const string Expected = "<div>\n  <script>\n    if (a < b)\n        c();\n\n    d();\n  </script>\n</div>\n";
        Assert.Equal(Expected, SourceFormatter.FormatHtml(Source));
    }

    [Theory]
    [InlineData("<svg><title/><g><path/></g></svg>", "<svg>\n  <title/>\n  <g>\n    <path/>\n  </g>\n</svg>\n")]
    [InlineData("<s:svg><s:style>a{b:c}</s:style></s:svg>", "<s:svg>\n  <s:style>\n    a {\n      b: c\n    }\n  </s:style>\n</s:svg>\n")]
    [InlineData("<svg><style><![CDATA[a{b:c}]]></style></svg>", "<svg>\n  <style>\n    <![CDATA[\n    a {\n      b: c\n    }\n    ]]>\n  </style>\n</svg>\n")]
    public void XmlHasOwnRules(string source, string expected)
    {
        Assert.Equal(expected, SourceFormatter.FormatXml(source));
    }

    [Theory]
    [InlineData("a{b:c;d:e}", "a {\n  b: c;\n  d: e\n}\n")]
    [InlineData("@import 'x';a:hover>b{}", "@import 'x';\na:hover>b {\n}\n")]
    [InlineData("a{b:url(x;y)}", "a {\n  b: url(x;y)\n}\n")]
    [InlineData("/*x*/a{/*y*/b:c}", "/*x*/\na {\n  /*y*/\n  b: c\n}\n")]
    [InlineData("a{&:hover{b:c}}", "a {\n  &:hover {\n    b: c\n  }\n}\n")]
    [InlineData("}}a{b:c", "}\n}\na {\n  b: c\n")]
    public void RulesAndDeclarationsHaveOwnLines(string source, string expected)
    {
        Assert.Equal(expected, SourceFormatter.FormatStyleSheet(source));
    }

    [Theory]
    [InlineData(0, 40, "<div>\n<div>\n<p>a</p>\n</div>\n</div>\n")]
    [InlineData(4, 40, "<div>\n    <div>\n        <p>a</p>\n    </div>\n</div>\n")]
    [InlineData(4, 1, "<div>\n    <div>\n    <p>a</p>\n    </div>\n</div>\n")]
    public void OptionsDefineIndentation(int size, int maximumDepth, string expected)
    {
        var options = new SourceFormatOptions(size, maximumDepth);
        Assert.Equal(expected, SourceFormatter.FormatHtml("<div><div><p>a</p></div></div>", options));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    public void NegativeOptionsAreNotPossible(int size, int maximumDepth)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SourceFormatOptions(size, maximumDepth));
    }

    [Theory]
    [InlineData("<p\n  title=\"a\n   b\"\n  id=c>x</p>", false, "<p title=\"a b\" id=c>x</p>\n")]
    [InlineData("<p\n  title=\"a\n   b\"\n  id=c>x</p>", true, "<p title=\"a\n   b\" id=c>x</p>\n")]
    [InlineData("<div><p\n title='a\r\nb' >x</p></div>", true, "<div>\n  <p title='a\r\nb' >x</p>\n</div>\n")]
    [InlineData("<p\na=\"b  c\"d>x</p>", true, "<p a=\"b  c\"d>x</p>\n")]
    [InlineData("<p\n a\n b=\"\"\n c = \" d \">x</p>", true, "<p a b=\"\" c = \" d \">x</p>\n")]
    [InlineData("<p a='b  c'>x</p\n >", true, "<p a='b  c'>x</p >\n")]
    public void AttributeValuesCanStay(string source, bool keepAttributeValues, string expected)
    {
        var options = new SourceFormatOptions(keepAttributeValues: keepAttributeValues);
        Assert.Equal(expected, SourceFormatter.FormatHtml(source, options));
        Assert.Equal(expected, SourceFormatter.FormatXml(source, options));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void OnlyWhiteSpaceChanges(int seed)
    {
        const int DocumentCount = 3_000;
        const int MaximumPieceCount = 30;
        var random = new Random(seed);
        var options = new SourceFormatOptions(keepAttributeValues: true);
        for (var i = 0; i < DocumentCount; i++)
        {
            var source = string.Concat(random.GetItems(Pieces, random.Next(MaximumPieceCount)));
            Assert.Equal(RemoveWhiteSpace(source), RemoveWhiteSpace(SourceFormatter.FormatHtml(source)));
            Assert.Equal(RemoveWhiteSpace(source), RemoveWhiteSpace(SourceFormatter.FormatXml(source, options)));
            Assert.Equal(RemoveWhiteSpace(source), RemoveWhiteSpace(SourceFormatter.FormatStyleSheet(source)));
            var html = SourceFormatter.FormatHtml(source, options);
            Assert.Equal(RemoveWhiteSpace(source), RemoveWhiteSpace(html));
            Assert.Equal(ReadAttributes(source), ReadAttributes(html));
        }
    }

    // All attributes of all tags, with the values that they have in a document
    private static List<string> ReadAttributes(string html)
    {
        var result = new List<string>();
        var tokenizer = new HtmlTokenizer(html);
        while (tokenizer.ReadToken() is { Kind: not HtmlTokenKind.EndOfFile } token)
        {
            for (var i = 0; i < token.AttributeCount; i++)
            {
                result.Add($"{token.Name} {token.GetAttributeName(i)}={token.GetAttributeValue(i)}");
            }
        }

        return result;
    }

    private static string RemoveWhiteSpace(string text)
    {
        return string.Concat(text.Where(static character => !char.IsWhiteSpace(character)));
    }
}
