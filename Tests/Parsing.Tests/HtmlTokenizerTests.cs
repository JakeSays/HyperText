using System;
using System.Collections.Generic;
using System.Text;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class HtmlTokenizerTests
{
    private const int LargeCount = 1_000_000;
    private const int AttemptCount = 3;

    // Blink's own tokenizer tests.
    [Theory]
    [InlineData("<script type='javascript'", "")]
    [InlineData("<?target data?>", "<?target data>")]
    [InlineData("<!DOC>", "<!--DOC-->")]
    [InlineData("Abc<!d>Hi", "\"Abc\"\n<!--d-->\n\"Hi\"")]
    [InlineData("<!DOCTYPE html pu", "<!DOCTYPE html quirks>")]
    public void BlinkCasesHaveTheSameResult(string markup, string expected)
    {
        Assert.Equal(expected, TokenLog.Read(markup));
    }

    [Theory]
    [InlineData("<!--[if mso]><p>x</p><![endif]-->", "<!--[if mso]><p>x</p><![endif]-->")]
    [InlineData("<!--[if !mso]><!-->x<!--<![endif]-->", "<!--[if !mso]><!-->\n\"x\"\n<!--<![endif]-->")]
    [InlineData("<![if !mso]>x<![endif]>", "<!--[if !mso]-->\n\"x\"\n<!--[endif]-->")]
    [InlineData("<o:p></o:p>", "<o:p>\n</o:p>")]
    [InlineData("<?xml:namespace prefix = o />", "<!--?xml:namespace prefix = o /-->")]
    [InlineData("<?xml version=\"1.0\"?>", "<!--?xml version=\"1.0\"?-->")]
    [InlineData("<?XML-Stylesheet x>", "<!--?XML-Stylesheet x-->")]
    [InlineData("<?xmlns x>", "<?xmlns x>")]
    [InlineData("<IMG SRC=a.png BORDER=0>", "<img border=\"0\" src=\"a.png\">")]
    [InlineData("<a href=\"?a=1&copy=2&lt;\">", "<a href=\"?a=1&copy=2<\">")]
    [InlineData("<td width=100%nowrap>", "<td width=\"100%nowrap\">")]
    [InlineData("1 < 2 <3", "\"1 < 2 <3\"")]
    public void EmailMarkupIsSplitLikeInChrome(string markup, string expected)
    {
        Assert.Equal(expected, TokenLog.Read(markup));
    }

    [Theory]
    [InlineData("<style>a > b { content: \"</p>\" }</style>x", "<style>\n\"a > b { content: \"</p>\" }\"\n</style>\n\"x\"")]
    [InlineData("<title>a &amp; <b></TITLE >x", "<title>\n\"a & <b>\"\n</title>\n\"x\"")]
    [InlineData("<title></title a=b/>x", "<title>\n</title>\n\"x\"")]
    [InlineData("<textarea></text</textarea>", "<textarea>\n\"</text\"\n</textarea>")]
    [InlineData("<xmp>&amp;</xmp>", "<xmp>\n\"&amp;\"\n</xmp>")]
    [InlineData("<script>if (a<b) '</b>'</script>x", "<script>\n\"if (a<b) '</b>'\"\n</script>\n\"x\"")]
    [InlineData("<script><!--<script>a</script>b</script>x", "<script>\n\"<!--<script>a</script>b\"\n</script>\n\"x\"")]
    [InlineData("<script><!--<script>a--></script>x", "<script>\n\"<!--<script>a-->\"\n</script>\n\"x\"")]
    [InlineData("<script><!--<b>a</script>x", "<script>\n\"<!--<b>a\"\n</script>\n\"x\"")]
    [InlineData("<plaintext></plaintext>&amp;", "<plaintext>\n\"</plaintext>&amp;\"")]
    [InlineData("<noscript><b></noscript>", "<noscript>\n<b>\n</noscript>")]
    public void SomeStartTagsMakeTheirContentText(string markup, string expected)
    {
        Assert.Equal(expected, TokenLog.Read(markup));
    }

    [Theory]
    [InlineData("before\rABCDEF\nafter", "\"before\\u000AABCDEF\\u000Aafter\"")]
    [InlineData("<input value=\"before\rABCDEF\nafter\">", "<input value=\"before\\u000AABCDEF\\u000Aafter\">")]
    [InlineData("<input value='before\rABCDEF\nafter'>", "<input value=\"before\\u000AABCDEF\\u000Aafter\">")]
    [InlineData("before\r\nafter", "\"before\\u000Aafter\"")]
    [InlineData("<input value=\"before\r\nafter\">", "<input value=\"before\\u000Aafter\">")]
    [InlineData("\r\r\n\n\r", "\"\\u000A\\u000A\\u000A\\u000A\"")]
    [InlineData("<!--\r\n-\r-->", "<!--\\u000A-\\u000A-->")]
    [InlineData("<a\r\nb\r=\r\n'c'\r>", "<a b=\"c\">")]
    [InlineData("<title>\r\n</title\r\n>", "<title>\n\"\\u000A\"\n</title>")]
    [InlineData("&#13;\n", "\"\\u000D\\u000A\"")]
    public void EveryLineBreakBecomesALineFeed(string markup, string expected)
    {
        Assert.Equal(expected, TokenLog.Read(markup));
    }

    [Theory]
    [InlineData(HtmlTokenizerState.Data, false, "\"ab\"")]
    [InlineData(HtmlTokenizerState.Data, true, "\"a\\uFFFDb\"")]
    [InlineData(HtmlTokenizerState.RcData, false, "\"ab\"")]
    [InlineData(HtmlTokenizerState.RcData, true, "\"a\\uFFFDb\"")]
    [InlineData(HtmlTokenizerState.RawText, false, "\"ab\"")]
    [InlineData(HtmlTokenizerState.RawText, true, "\"a\\uFFFDb\"")]
    [InlineData(HtmlTokenizerState.ScriptData, false, "\"a\\uFFFDb\"")]
    [InlineData(HtmlTokenizerState.PlainText, false, "\"a\\uFFFDb\"")]
    [InlineData(HtmlTokenizerState.CDataSection, false, "\"a\\uFFFDb\"")]
    internal void TheStateDecidesWhatHappensToANull(HtmlTokenizerState state, bool replacesNulls, string expected)
    {
        var tokenizer = new HtmlTokenizer("a\0b", false)
        {
            State = state,
            ReplaceNulls = replacesNulls,
        };
        Assert.Equal(expected, TokenLog.Read(tokenizer));
    }

    [Fact]
    public void ANullInsideMarkupIsReplaced()
    {
        Assert.Equal("<a\\uFFFD b\\uFFFD=\"c\\uFFFD\">\n<!--\\uFFFD-->", TokenLog.Read("<a\0 b\0=c\0><!--\0-->"));
    }

    [Fact]
    public void OnlyAsciiLettersOfNamesBecomeLowercase()
    {
        Assert.Equal("<a\\u00C9\\u212A \\u0130b=\"\">", TokenLog.Read("<A\u00C9\u212A \u0130B>"));
    }

    [Fact]
    public void CDataSectionsOnlyExistWhereTheyAreAllowed()
    {
        const string Markup = "<![CDATA[a]]]><b>]]>c";
        Assert.Equal("<!--[CDATA[a]]]-->\n<b>\n\"]]>c\"", TokenLog.Read(Markup));
        var tokenizer = new HtmlTokenizer(Markup) { AllowCData = true };
        Assert.Equal("\"a]\"\n<b>\n\"]]>c\"", TokenLog.Read(tokenizer));
    }

    [Fact]
    public void RepeatedAttributesStayInTheToken()
    {
        var tokenizer = new HtmlTokenizer("<p a=1 b A=2>");
        var token = tokenizer.ReadToken();
        Assert.Equal(3, token.AttributeCount);
        Assert.Equal("a", token.GetAttributeName(0));
        Assert.Equal("1", token.GetAttributeValue(0));
        Assert.Equal("b", token.GetAttributeName(1));
        Assert.Equal("", token.GetAttributeValue(1));
        Assert.Equal("a", token.GetAttributeName(2));
        Assert.Equal("2", token.GetAttributeValue(2));
    }

    [Fact]
    public void FirstOfRepeatedAttributesIsFound()
    {
        var token = new HtmlTokenizer("<p a=1 B A=2>").ReadToken();
        Assert.Equal(0, token.FindAttribute("a"));
        Assert.Equal(1, token.FindAttribute("b"));
        Assert.Equal(-1, token.FindAttribute("c"));
        Assert.Equal(-1, new HtmlTokenizer("text").ReadToken().FindAttribute("a"));
    }

    // The part of a name or a value that belongs to another kind of token is empty.
    [Theory]
    [InlineData("<P>", "p", "", "")]
    [InlineData("</P>", "p", "", "")]
    [InlineData("<!DOCTYPE HTML>", "html", "", "")]
    [InlineData("x", "", "x", "")]
    [InlineData("<!--x-->", "", "x", "")]
    [InlineData("<?x y?>", "", "y", "x")]
    [InlineData("", "", "", "")]
    public void EachKindHasItsOwnTexts(string markup, string name, string data, string target)
    {
        var token = new HtmlTokenizer(markup).ReadToken();
        Assert.Equal(name, token.Name);
        Assert.Equal(data, token.Data);
        Assert.Equal(target, token.Target);
    }

    [Fact]
    public void TokensCoverWholeText()
    {
        const string Markup = "a&amp;b<title>c</title>\r\n</>d<!--e--><p";
        var tokenizer = new HtmlTokenizer(Markup);
        var parts = new List<string>();
        HtmlTokenKind kind;
        do
        {
            kind = tokenizer.ReadToken().Kind;
            parts.Add($"{kind}: {Markup[tokenizer.TokenStart..tokenizer.TokenEnd]}");
        }
        while (kind is not HtmlTokenKind.EndOfFile);

        Assert.Equal(
            ["Text: a&amp;b", "StartTag: <title>", "Text: c", "EndTag: </title>", "Text: \r\n", "Text: </>d", "Comment: <!--e-->", "EndOfFile: <p"],
            parts);
    }

    [Theory]
    [InlineData(false, "<noscript>\n<b>\n</noscript>")]
    [InlineData(true, "<noscript>\n\"<b>\"\n</noscript>")]
    public void ContentOfNoscriptDependsOnScripting(bool isScriptingEnabled, string expected)
    {
        var tokenizer = new HtmlTokenizer("<noscript><b></noscript>") { IsScriptingEnabled = isScriptingEnabled };
        Assert.Equal(expected, TokenLog.Read(tokenizer));
    }

    // In a document, the NUL would become U+FFFD here, too.
    [Fact]
    public void NullStaysVisibleInTextElements()
    {
        Assert.Equal("\"a\"\n<title>\n\"b\\uFFFD\"\n</title>", TokenLog.Read("a\0<title>b\0</title>"));
    }

    [Theory]
    [InlineData(HtmlTextMode.Markup, "<b>\n\"&\"\n</b>\n</x>\n\"c\"")]
    [InlineData(HtmlTextMode.EscapableText, "\"<b>&</b>\"\n</x>\n\"c\"")]
    [InlineData(HtmlTextMode.RawText, "\"<b>&amp;</b>\"\n</x>\n\"c\"")]
    [InlineData(HtmlTextMode.Script, "\"<b>&amp;</b>\"\n</x>\n\"c\"")]
    [InlineData(HtmlTextMode.PlainText, "\"<b>&amp;</b></x>c\"")]
    public void CallerCanChooseTextMode(HtmlTextMode mode, string expected)
    {
        var tokenizer = new HtmlTokenizer("<x><b>&amp;</b></x>c");
        tokenizer.ReadToken();
        tokenizer.SetTextMode(mode);
        Assert.Equal(expected, TokenLog.Read(tokenizer));
    }

    // In SVG, a title contains markup.
    [Fact]
    public void CallerCanReplaceTextModeOfTag()
    {
        var tokenizer = new HtmlTokenizer("<title><b></title>");
        tokenizer.ReadToken();
        tokenizer.SetTextMode(HtmlTextMode.Markup);
        Assert.Equal("<b>\n</title>", TokenLog.Read(tokenizer));
    }

    [Fact]
    public void TextModeCanApplyToWholeText()
    {
        var tokenizer = new HtmlTokenizer("<b>&amp;</b>");
        tokenizer.SetTextMode(HtmlTextMode.EscapableText);
        Assert.Equal("\"<b>&</b>\"", TokenLog.Read(tokenizer));
    }

    // After the text, the tokenizer has already read a part of the end tag.
    [Fact]
    public void TextModeCannotChangeAfterText()
    {
        var tokenizer = new HtmlTokenizer("<title>a</title b>c");
        tokenizer.ReadToken();
        tokenizer.ReadToken();
        Assert.Throws<InvalidOperationException>(() => tokenizer.SetTextMode(HtmlTextMode.Markup));
        Assert.Equal("</title>\n\"c\"", TokenLog.Read(tokenizer));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\0")]
    [InlineData("<p")]
    [InlineData("<p a='")]
    [InlineData("</p ")]
    public void TheEndIsReportedAgainAfterTheEnd(string markup)
    {
        var tokenizer = new HtmlTokenizer(markup);
        Assert.Equal(HtmlTokenKind.EndOfFile, tokenizer.ReadToken().Kind);
        Assert.Equal(HtmlTokenKind.EndOfFile, tokenizer.ReadToken().Kind);
    }

    // Each of these is slow if any part of the tokenizer reads the same input again and again.
    [Theory]
    [InlineData("", "<", 1)]
    [InlineData("", "&", 1)]
    [InlineData("", "</", 1)]
    [InlineData("<!--", "-", 1)]
    [InlineData("<!--", "--!", 1)]
    [InlineData("<a", " a", 1)]
    [InlineData("<a b=\"", "&amp", 1)]
    [InlineData("&#", "9", 1)]
    [InlineData("<?", "a", 1)]
    [InlineData("<title>", "</title", 2)]
    [InlineData("<script><!--", "<script", 2)]
    [InlineData("<!DOCTYPE a PUBLIC \"", "b", 1)]
    [InlineData("", "\r", 1)]
    public void LargeInputsTakeLinearTime(string start, string repeated, int minimumTokenCount)
    {
        var markup = new StringBuilder(start).Insert(start.Length, repeated, LargeCount).ToString();
        var isTitle = start.Contains("title", StringComparison.Ordinal);
        var isFastEnough = false;

        // Other tests can keep the processors busy. Repeated reads are too slow in every attempt.
        for (var attempt = 0; attempt < AttemptCount && !isFastEnough; attempt++)
        {
            var startTime = TimeProvider.System.GetTimestamp();
            Assert.True(CountTokens(markup, isTitle) >= minimumTokenCount);
            isFastEnough = TimeProvider.System.GetElapsedTime(startTime) < TimeSpan.FromSeconds(5);
        }

        Assert.True(isFastEnough);
    }

    private static int CountTokens(string markup, bool isTitle)
    {
        var tokenizer = new HtmlTokenizer(markup);
        var tokenCount = 0;
        HtmlToken token;
        do
        {
            token = tokenizer.ReadToken();
            tokenCount++;
            if (token.Kind is HtmlTokenKind.StartTag)
            {
                tokenizer.State = isTitle
                    ? HtmlTokenizerState.RcData
                    : HtmlTokenizerState.ScriptData;
            }
        }
        while (token.Kind is not HtmlTokenKind.EndOfFile);

        return tokenCount;
    }
}
