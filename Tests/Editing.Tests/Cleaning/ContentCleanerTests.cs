using Xunit;

namespace HyperText.Editing.Tests.Cleaning;

public sealed class ContentCleanerTests
{
    private const string Doctype = "<!DOCTYPE html>";

    [Theory]
    [InlineData("<xmp>a<b>\nc</xmp>", "<pre>a&lt;b&gt;\nc</pre>")]
    [InlineData("<style>p { color: red }</style><p>a</p>", "<p style=\"color: red\">a</p>")]
    [InlineData("<style>p { color: red }</style><p style=\"color: blue\">a</p>", "<p style=\"color: blue\">a</p>")]
    [InlineData("<style>p { color: red !important }</style><p style=\"color: blue\">a</p>", "<p style=\"color: red\">a</p>")]
    [InlineData("<style>.a { font-weight: bold }</style><p class=\"a\">a</p>", "<p class=\"a\" style=\"font-weight: bold\">a</p>")]
    [InlineData("<style>:root { --c: red } p { color: var(--c) }</style><p>a</p>", "<p style=\"color: red\">a</p>")]
    [InlineData("<style>:root { --c: red }</style><p style=\"color: var(--c)\">a</p>", "<p style=\"color: red\">a</p>")]
    [InlineData("<p style=\"MARGIN:0; mso-line-height-rule:exactly\">a</p>", "<p style=\"MARGIN:0; mso-line-height-rule:exactly\">a</p>")]
    [InlineData("<style>p { color: red }</style><p style=\"margin: 0; mso-line-height-rule: exactly;\">a</p>", "<p style=\"margin: 0px; color: red; mso-line-height-rule: exactly\">a</p>")]
    public void MovesRulesIntoAttributes(string markup, string expected)
    {
        Assert.Equal(expected, CleanedMessage.Clean(Doctype + markup));
    }

    // A picture becomes a usual image, and its text stays available for programs that do not display it. Everything else that a browser could display there
    // is gone, and the content of the tag stays.
    [Theory]
    [InlineData("<object data=\"b.png\" type=\"image/png\" width=\"9\" title=\"t\">a <b>b</b></object>", "<img width=\"9\" title=\"t\" alt=\"a b\" src=\"https://a.example/b.png\">")]
    [InlineData("<object data=\"b.svg\"><img src=\"c.png\" alt=\"a\"></object>", "<img alt=\"a\" src=\"https://a.example/b.svg\">")]
    [InlineData("<object data=\"b.png\" classid=\"c\">a</object>", "a")]
    [InlineData("<object data=\"b.html\">a</object>", "a")]
    [InlineData("<object data=\"data:image/png,b\">a</object>", "a")]
    [InlineData("<object data=\"b.html\"></object>", "")]
    [InlineData("<embed src=\"b.png\"><embed src=\"b.html\">", "<img src=\"https://a.example/b.png\">")]
    [InlineData("<style>embed { width: 40px; height: 20px }</style><embed src=\"b\" type=\"image/gif\">", "<img style=\"height: 20px; width: 40px\" src=\"https://a.example/b\">")]
    public void PicturesOfObjectsBecomeImages(string markup, string expected)
    {
        Assert.Equal(expected, CleanedMessage.Clean(Doctype + markup, address: "https://a.example/"));
    }

    // In another message, the root element and the window have other sizes.
    [Theory]
    [InlineData("<style>html { font-size: 10px } p { margin-left: 2rem }</style><p>a</p>", "margin-left: 20px")]
    [InlineData("<style>p { width: 50vw }</style><p>a</p>", "width: 400px")]
    [InlineData("<style>p { width: calc(100vw - 1em) }</style><p>a</p>", "width: 784px")]
    [InlineData("<style>p { color: light-dark(red, blue) }</style><p>a</p>", "color: #ff0000")]
    [InlineData("<style>p { margin-left: 2em }</style><p>a</p>", "margin-left: 2em")]
    public void ReplacesValuesThatDependOnTheDocument(string markup, string expected)
    {
        Assert.Contains($"<p style=\"{expected}\">a</p>", CleanedMessage.Clean(Doctype + markup));
    }

    [Theory]
    [InlineData(800, "<p>wide</p>")]
    [InlineData(400, "<p>narrow</p>")]
    public void KeepsTheLayoutForTheWidth(float width, string expected)
    {
        const string Markup = """
            <!DOCTYPE html><style>
            .narrow { display: none }
            @media (max-width: 500px) { .wide { display: none } .narrow { display: block } }
            </style><p class="wide">wide</p><p class="narrow">narrow</p>
            """;
        var result = CleanedMessage.Clean(Markup, width)
            .Replace(" class=\"wide\"", "")
            .Replace(" class=\"narrow\"", "")
            .Replace(" style=\"display: block\"", "");
        Assert.Equal(expected, result.Trim());
    }

    [Theory]
    [InlineData("<div style=\"display: none\">secret</div>")]
    [InlineData("<div hidden>secret</div>")]
    [InlineData("<div style=\"visibility: hidden\">secret</div>")]
    [InlineData("<div style=\"opacity: 0\"><b>secret</b></div>")]
    [InlineData("<div style=\"opacity: 0.1\"><div style=\"opacity: 0.1\">secret</div></div>")]
    [InlineData("<div style=\"filter: opacity(0)\">secret</div>")]
    [InlineData("<div style=\"font-size: 0\">secret</div>")]
    [InlineData("<div style=\"font-size: 1px\">secret</div>")]
    [InlineData("<div style=\"max-height: 0; overflow: hidden\">secret</div>")]
    [InlineData("<div style=\"width: 0; overflow: hidden\">secret</div>")]
    [InlineData("<div style=\"height: 0; overflow: auto\">secret</div>")]
    [InlineData("<div style=\"height: 20px; overflow: hidden\">a<br><br><br>secret</div>")]
    [InlineData("<div style=\"text-indent: -9999px\">secret</div>")]
    [InlineData("<div style=\"position: absolute; left: -9999px\">secret</div>")]
    [InlineData("<div style=\"margin-top: -500px\">secret</div>")]
    [InlineData("<div style=\"position: absolute; clip: rect(0, 0, 0, 0)\">secret</div>")]
    [InlineData("<div style=\"position: absolute; width: 1px; height: 1px; overflow: hidden\">secret</div>")]
    [InlineData("<div style=\"clip-path: inset(100%)\">secret</div>")]
    [InlineData("<div style=\"clip-path: circle(0)\">secret</div>")]
    [InlineData("<div style=\"transform: scale(0)\">secret</div>")]
    [InlineData("<div style=\"transform: translateX(-2000px)\">secret</div>")]
    [InlineData("<div style=\"color: transparent\">secret</div>")]
    [InlineData("<div style=\"color: white\">secret</div>")]
    [InlineData("<div style=\"color: #fefefe\">secret</div>")]
    [InlineData("<div style=\"background: black\"><span style=\"color: #000\">secret</span></div>")]
    [InlineData("<table bgcolor=\"navy\"><tr><td><font color=\"navy\">secret</font></td></tr></table>")]
    [InlineData("<details>secret</details>")]
    [InlineData("<input type=\"hidden\" value=\"secret\">")]
    [InlineData("<!-- secret -->")]
    [InlineData("<template>secret</template>")]
    [InlineData("<title>secret</title>")]
    [InlineData("<style>p::before { content: 'secret'; display: none }</style><p>a</p>")]
    [InlineData("<style>p::before { content: 'secret'; opacity: 0 }</style><p>a</p>")]
    public void RemovesHiddenText(string markup)
    {
        var result = CleanedMessage.Clean($"{Doctype}<p>visible</p>{markup}");
        Assert.Contains("visible", result);
        Assert.DoesNotContain("secret", result);
    }

    // In case of doubt, text stays.
    [Theory]
    [InlineData("<div style=\"background: black; color: white\">text</div>")]
    [InlineData("<div style=\"background: linear-gradient(red, blue); color: white\">text</div>")]
    [InlineData("<div style=\"background: url(a.png); color: white\">text</div>")]
    [InlineData("<div style=\"background: linear-gradient(red, blue); background-clip: text; color: transparent\">text</div>")]
    [InlineData("<div style=\"color: white; text-shadow: 0 0 2px black\">text</div>")]
    [InlineData("<div style=\"height: 20px; overflow: auto\">a<br><br><br>text</div>")]
    [InlineData("<div style=\"margin-left: 2000px\">text</div>")]
    [InlineData("<div style=\"visibility: hidden\"><b style=\"visibility: visible\">text</b></div>")]
    [InlineData("<div style=\"font-size: 0\"><b style=\"font-size: 12px\">text</b></div>")]
    [InlineData("<div style=\"position: absolute; left: -10px\">text</div>")]
    [InlineData("<details open>text</details>")]
    [InlineData("<svg width=\"50\" height=\"50\"><text y=\"20\">text</text></svg>")]
    [InlineData("<select><option>a<option>text</select>")]
    [InlineData("<noscript><b>text</b></noscript>")]
    [InlineData("<div style=\"color: white\"><div style=\"position: absolute; background: black\">text</div></div>")]
    [InlineData("<div style=\"position: absolute; width: 300px; height: 300px; background: black\"></div><p style=\"position: relative; color: white\">text</p>")]
    public void KeepsVisibleText(string markup)
    {
        Assert.Contains(">text<", CleanedMessage.Clean($"{Doctype}<p>first</p>{markup}"));
    }

    [Theory]
    [InlineData("<script>run()</script><p>a</p>", "<p>a</p>")]
    [InlineData("<p onclick=\"run()\">a</p>", "<p>a</p>")]
    [InlineData("<p contenteditable=\"true\">a</p>", "<p>a</p>")]
    [InlineData("<a href=\" javascript:run()\" target=\"_blank\">a</a>", "<span>a</span>")]
    // Such an anchor would prevent links in its content.
    [InlineData("<a name=\"b\" style=\"color: red\">a</a>", "<span id=\"b\" style=\"color: red\">a</span>")]
    [InlineData("<a name=\"b\" id=\"c\">a</a>", "<span id=\"c\">a</span>")]
    [InlineData("<a href=\"https://a.example/\" ping=\"https://b.example/\">a</a>", "<a href=\"https://a.example/\">a</a>")]
    [InlineData("<iframe src=\"https://a.example/\"></iframe><p>a</p>", "<p>a</p>")]
    [InlineData("<svg width=\"9\" height=\"9\"><script>run()</script><rect onload=\"run()\"></rect></svg>", "<svg width=\"9\" height=\"9\"><rect></rect></svg>")]
    public void RemovesScripts(string markup, string expected)
    {
        Assert.Equal(expected, CleanedMessage.Clean(Doctype + markup));
    }

    [Theory]
    [InlineData("<img src=\"https://a.example/t.gif\" width=\"1\" height=\"1\">", "<span style=\"width: 1px; height: 1px; display: inline-block\"></span>")]
    [InlineData("<img src=\"https://a.example/t.gif\" style=\"position: absolute; width: 1px; height: 1px\">", "")]
    [InlineData("<img src=\"https://a.example/t.gif\" style=\"display: none\">", "")]
    [InlineData("<img src=\"https://a.example/a.gif\" width=\"20\" height=\"1\">", "<img src=\"https://a.example/a.gif\" width=\"20\" height=\"1\">")]
    [InlineData("<img src=\"https://a.example/a.gif\">", "<img src=\"https://a.example/a.gif\">")]
    public void ReplacesTrackingImages(string markup, string expected)
    {
        var result = CleanedMessage.Clean(Doctype + markup);
        Assert.Equal(expected.Length == 0, result.Length == 0);
        Assert.Equal(expected.Contains("a.example"), result.Contains("a.example"));
        Assert.Equal(expected.StartsWith("<span"), result.StartsWith("<span") && result.Contains("inline-block") && result.Contains("width: 1px"));
    }

    [Theory]
    [InlineData(800, "https://a.example/wide.png")]
    [InlineData(400, "https://a.example/narrow.png")]
    public void KeepsTheDisplayedPicture(float width, string expected)
    {
        const string Markup = """
            <!DOCTYPE html><picture><source media="(max-width: 500px)" srcset="https://a.example/narrow.png">
            <img src="https://a.example/wide.png"></picture>
            """;
        Assert.Equal($"<picture><img src=\"{expected}\"></picture>", CleanedMessage.Clean(Markup, width).Trim());
    }

    [Theory]
    [InlineData("<style>p::before { content: 'x'; color: red }</style><p>a</p>", "<p><span style=\"color: red\">x</span>a</p>")]
    [InlineData("<style>p::after { content: attr(id) }</style><p id=\"y\">a</p>", "<p id=\"y\">a<span>y</span></p>")]
    [InlineData("<style>p { counter-increment: n } p::before { content: counter(n) }</style><p>a</p><p>b</p>", "<p style=\"counter-increment: n 1\"><span>1</span>a</p><p style=\"counter-increment: n 1\"><span>2</span>b</p>")]
    [InlineData("<q>a</q>", "<q>a</q>")]
    [InlineData("<style>q::before { content: '«' }</style><q>a</q>", "<span><span>«</span>a</span>")]
    public void KeepsGeneratedContent(string markup, string expected)
    {
        Assert.Equal(expected, CleanedMessage.Clean(Doctype + markup));
    }

    // A message can contain neither "html" nor "body", so normal blocks replace them.
    [Theory]
    [InlineData("<body style=\"margin: 0; padding: 0; width: 100%; height: 100%\"><p>a</p></body>", "<p>a</p>")]
    [InlineData("<body bgcolor=\"#ff0000\" text=\"#00ff00\"><p>a</p></body>", "<div style=\"background-color: #ff0000; color: #00ff00\"><p>a</p></div>")]
    [InlineData("<html dir=\"rtl\" lang=\"ar\"><body><p>a</p></body></html>", "<div dir=\"rtl\" lang=\"ar\" style=\"direction: rtl\"><p>a</p></div>")]
    [InlineData("<body link=\"#ff0000\"><a href=\"https://a.example/\">a</a></body>", "<a href=\"https://a.example/\" style=\"color: #ff0000\">a</a>")]
    public void TurnsThePageIntoBlocks(string markup, string expected)
    {
        Assert.Equal(expected, CleanedMessage.Clean(Doctype + markup));
    }

    // The new text must stay visible, whatever the original contains.
    [Theory]
    [InlineData("<div style=\"position: fixed; top: 0\">a</div>", "position: relative")]
    [InlineData("<div style=\"position: absolute; top: 0\">a</div>", "position: relative")]
    [InlineData("<div style=\"float: left\">a</div>", "display: flow-root")]
    public void KeepsMovedBoxesInside(string markup, string expected)
    {
        var result = CleanedMessage.Clean(Doctype + markup);
        Assert.StartsWith("<div style=\"" + expected, result);
        Assert.DoesNotContain("fixed", result);
    }

    [Theory]
    [InlineData("<a href=\"b.html\">a</a>", "<a href=\"https://a.example/b.html\">a</a>")]
    [InlineData("<a href=\"#b\">a</a>", "<a href=\"#b\">a</a>")]
    [InlineData("<img src=\"cid:1@a.example\">", "<img src=\"cid:1@a.example\">")]
    public void CompletesAddresses(string markup, string expected)
    {
        Assert.Equal(expected, CleanedMessage.Clean(Doctype + markup, address: "https://a.example/a.html"));
    }

    // Hidden text can keep other text apart, so an empty box replaces it.
    [Theory]
    [InlineData("<p>a<span style=\"visibility: hidden\">secret</span>b</p>", true)]
    [InlineData("<p>a<span style=\"color: white\">secret</span>b</p>", true)]
    [InlineData("<p>a<span style=\"display: none\">secret</span>b</p>", false)]
    [InlineData("<p>a<span style=\"position: absolute; left: -999px\">secret</span>b</p>", false)]
    public void KeepsThePlaceOfHiddenText(string markup, bool hasSpacer)
    {
        Assert.Equal(hasSpacer, CleanedMessage.Clean(Doctype + markup).Contains("display: inline-block; vertical-align: top; width: "));
    }

    // The parser ignores the first line break in the element.
    [Theory]
    [InlineData("<pre>\n\na</pre>", "<pre><br>a</pre>")]
    [InlineData("<pre>\na</pre>", "<pre>a</pre>")]
    public void KeepsTheFirstLineOfPreformattedText(string markup, string expected)
    {
        Assert.Equal(expected, CleanedMessage.Clean(Doctype + markup));
    }

    [Fact]
    public void RemovesTheClassesOfTheEditor()
    {
        const string Markup = "<div class=\"htmlcontrol-quote\">a</div><div class=\"b htmlcontrol-signature\">c</div>";
        Assert.Equal("<div>a</div><div class=\"b\">c</div>", CleanedMessage.Clean(Doctype + Markup));
    }
}
