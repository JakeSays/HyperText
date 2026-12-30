using HyperText.Editing.Cleaning;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Editing.Tests.Cleaning;

public sealed class PasteFilterTests
{
    [Theory]
    [InlineData("<p>a</p>", "<p>a</p>")]
    [InlineData("<p class=\"b\" id=\"c\" data-d=\"e\">a</p>", "<p>a</p>")]
    [InlineData("<div style=\"display: flex; position: relative; color: red\">a</div>", "<div style=\"color: red\">a</div>")]
    [InlineData("<section><p>a</p><p>b</p></section>", "<p>a</p><p>b</p>")]
    [InlineData("<article>a</article>", "<div>a</div>")]
    [InlineData("<listing>a\nb</listing>", "<pre>a\nb</pre>")]
    [InlineData("<span>a</span><label>b</label>", "ab")]
    [InlineData("<span style=\"display: block\">a</span><span style=\"display: block\">b</span>", "<div>a</div><div>b</div>")]
    [InlineData("<button>a</button><input value=\"b\"><select><option>c</select>", "a")]
    [InlineData("<svg width=\"9\" height=\"9\"><rect width=\"9\" height=\"9\"></rect></svg><p>a</p>", "<p>a</p>")]
    [InlineData("<p>a</p><div></div><p><b></b></p>", "<p>a</p>")]
    [InlineData("<p>&nbsp;</p>", "<p><br></p>")]
    [InlineData("<p style=\"font-family: serif\">a</p>", "<p style=\"font-family: serif\">a</p>")]
    [InlineData("<p style=\"font-family: initial\">a</p>", "<p>a</p>")]
    public void KeepsWhatBelongsIntoAMessage(string markup, string expected)
    {
        Assert.Equal(expected, Filter(markup));
    }

    // White text would disappear if its background was missing.
    [Theory]
    [InlineData("<div style=\"background: linear-gradient(red, blue); color: white\">a</div>", "linear-gradient(red, blue)", true)]
    [InlineData("<div style=\"background: url(https://a.example/b.png); color: white\">a</div>", "https://a.example/b.png", true)]
    [InlineData("<div style=\"background: url(file:///home/b/c.png); color: white\">a</div>", "file:", false)]
    public void KeepsBackgrounds(string markup, string text, bool isKept)
    {
        Assert.Equal(isKept, Filter(markup).Contains(text));
    }

    [Theory]
    [InlineData("<a href=\"https://a.example/\">a</a>", "<a href=\"https://a.example/\">a</a>")]
    [InlineData("<a href=\"mailto:b@a.example\">a</a>", "<a href=\"mailto:b@a.example\">a</a>")]
    [InlineData("<a href=\"file:///home/b/c.txt\">a</a>", "a")]
    [InlineData("<a href=\"#b\">a</a>", "a")]
    [InlineData("<a>a</a>", "a")]
    [InlineData("<img src=\"https://a.example/b.png\">", "<img src=\"https://a.example/b.png\">")]
    [InlineData("<img src=\"file:///home/b/c.png\" alt=\"a\">", "a")]
    [InlineData("<img src=\"file:///home/b/c.png\">", "")]
    public void KeepsSafeAddresses(string markup, string expected)
    {
        Assert.Equal(expected, Filter(markup));
    }

    // Chrome copies the text of a page like this.
    [Fact]
    public void RemovesUsualValues()
    {
        const string Markup = """
            <meta charset="utf-8"><span style="color: rgb(32, 33, 34); font-family: sans-serif; font-size: 16px; font-style: normal; font-variant-ligatures: normal; font-variant-caps: normal; font-weight: 400; letter-spacing: normal; orphans: 2; text-align: start; text-indent: 0px; text-transform: none; widows: 2; word-spacing: 0px; -webkit-text-stroke-width: 0px; white-space: normal; text-decoration-thickness: initial; text-decoration-style: initial; text-decoration-color: initial; display: inline !important; float: none;">a</span>
            """;
        Assert.Equal("<span style=\"color: #202122; font-family: sans-serif; font-size: 16px\">a</span>", Filter(Markup).Trim());
    }

    // Google Docs puts everything into an element for bold text that is not bold.
    [Fact]
    public void RemovesTheElementOfGoogleDocs()
    {
        const string Markup = """
            <b style="font-weight:normal;" id="docs-internal-guid-1"><p dir="ltr" style="line-height:1.38;margin-top:0pt;margin-bottom:0pt;"><span style="font-size:11pt;font-weight:700;">a</span></p></b>
            """;
        const string Expected = "<p dir=\"ltr\" style=\"margin-top: 0pt; margin-bottom: 0pt; line-height: 1.38\"><span style=\"font-weight: 700; font-size: 11pt\">a</span></p>";
        var result = Filter(Markup).Trim();
        Assert.StartsWith("<p dir=\"ltr\" style=\"", result);
        Assert.Contains("font-weight: 700", result);
        Assert.Equal(Expected.Length, result.Length);
    }

    [Theory]
    [InlineData("<p style=\"color: red; font: bold 20px Arial\">a</p>", "<p style=\"font-weight: bold\">a</p>")]
    [InlineData("<font color=\"red\" face=\"Arial\">a <i>b</i></font>", "a <i>b</i>")]
    [InlineData("<h2>a</h2><ul><li>b</li></ul>", "<h2>a</h2><ul><li>b</li></ul>")]
    [InlineData("<a href=\"https://a.example/\" style=\"color: red\">a</a>", "<a href=\"https://a.example/\">a</a>")]
    [InlineData("<table><tbody><tr><td style=\"border: 1px solid red; color: red\">a</td></tr></tbody></table>", "<table><tbody><tr><td style=\"border: 1px solid red\">a</td></tr></tbody></table>")]
    public void TakesOverTheLookOfTheDestination(string markup, string expected)
    {
        Assert.Equal(expected, Filter(markup, PasteMode.MatchDestination));
    }

    [Fact]
    public void CreatesListsFromWord()
    {
        const string Markup = """
            <html xmlns:o="urn:schemas-microsoft-com:office:office"><head><style>
            p.MsoNormal, p.MsoListParagraph { margin: 0in; font-size: 11.0pt; font-family: "Calibri", sans-serif; }
            </style></head><body lang=EN-US>
            <!--StartFragment--><p class=MsoNormal>Before<o:p></o:p></p>
            <p class=MsoListParagraph style='margin-left:.5in;text-indent:-.25in;mso-list:l0 level1 lfo1'><![if !supportLists]><span style='font-family:Symbol'><span style='mso-list:Ignore'>·<span style='font:7.0pt "Times New Roman"'>&nbsp;&nbsp; </span></span></span><![endif]>One<o:p></o:p></p>
            <p class=MsoListParagraph style='margin-left:1.0in;text-indent:-.25in;mso-list:l0 level2 lfo1'><![if !supportLists]><span style='mso-list:Ignore'>1.<span>&nbsp; </span></span><![endif]>Inner</p>
            <p class=MsoListParagraph style='margin-left:.5in;text-indent:-.25in;mso-list:l0 level1 lfo1'><![if !supportLists]><span style='mso-list:Ignore'>·<span>&nbsp; </span></span><![endif]>Two</p>
            <p class=MsoNormal><o:p>&nbsp;</o:p></p>
            <p class=MsoListParagraph style='margin-left:.5in;text-indent:-.25in;mso-list:l1 level1 lfo2'><![if !supportLists]><span style='mso-list:Ignore'>c)<span>&nbsp; </span></span><![endif]>Other</p><!--EndFragment-->
            </body></html>
            """;
        const string Expected = "<p>Before</p><ul><li>One<ol><li>Inner</li></ol></li><li>Two</li></ul><p><br></p><ol type=\"c\"><li>Other</li></ol>";
        Assert.Equal(Expected, Filter(Markup, PasteMode.MatchDestination).ReplaceLineEndings("").Trim());
    }

    private static string Filter(string markup, PasteMode mode = PasteMode.KeepFormatting)
    {
        var content = CleanedMessage.Create("<!DOCTYPE html>" + markup);
        PasteFilter.Apply(content, mode);
        return content.InnerHtml;
    }
}
