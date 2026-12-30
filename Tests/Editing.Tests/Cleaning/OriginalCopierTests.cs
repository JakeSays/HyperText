using HyperText.Dom;
using HyperText.Editing.Cleaning;
using HyperText.Editing.Email;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Editing.Tests.Cleaning;

public sealed class OriginalCopierTests
{
    private const string Isolation = "display: flow-root; position: relative; z-index: 0";
    private const string RootStart = "<div class=\"htmlcontrol-original-1\" style=\"" + Isolation + "\">";

    [Theory]
    [InlineData("<p>a</p>", "<div><p>a</p></div></div>")]
    // Hidden elements stay.
    [InlineData("<p class=\"wide\">a</p><p class=\"narrow\" style=\"display: none\">b</p>", "<div><p class=\"wide\">a</p><p class=\"narrow\" style=\"display: none\">b</p></div></div>")]
    [InlineData("a<!-- b --><script>c</script><p onclick=\"d()\">e</p>", "<div>a<p>e</p></div></div>")]
    [InlineData("a<img src=\"https://b.example/c.gif\" width=\"1\" height=\"1\">", "<div>a<span style=\"height: 1px; width: 1px; display: inline-block\"></span></div></div>")]
    [InlineData("a<img src=\"https://b.example/c.gif\" width=\"1\" height=\"1\" style=\"display: none\">", "<div>a</div></div>")]
    [InlineData("<a name=\"b\">c</a>", "<div><span id=\"b\">c</span></div></div>")]
    [InlineData("<pre>\n\na</pre>", "<div><pre><br>a</pre></div></div>")]
    [InlineData("<xmp>a<b></xmp>", "<div><pre>a&lt;b&gt;</pre></div></div>")]
    [InlineData("<picture><source srcset=\"b.png 400w, c.png 2x\" sizes=\"50vw\"><img src=\"d.png\"></picture>", "<div><picture><source srcset=\"https://a.example/b.png 400w, https://a.example/c.png 2x\" sizes=\"50vw\"><img src=\"https://a.example/d.png\"></picture></div></div>")]
    [InlineData("<p style=\"position: fixed; background: url(b.png); mso-x: 1\">a</p>", "<div><p style=\"position: absolute; background: url(&quot;https://a.example/b.png&quot;); mso-x: 1\">a</p></div></div>")]
    [InlineData("<div class=\"htmlcontrol-quote b\">a</div>", "<div><div class=\"b\">a</div></div></div>")]
    [InlineData("<object data=\"b.html\"><p>a</p></object>", "<div><p>a</p></div></div>")]
    // A picture becomes a usual image.
    [InlineData("<object data=\"b.png\" class=\"c\" name=\"d\" style=\"float: left\"><p>a</p></object>", "<div><img class=\"c\" alt=\"a\" src=\"https://a.example/b.png\" style=\"float: left\"></div></div>")]
    [InlineData("a<embed src=\"b\" type=\"image/png\" width=\"1\" height=\"1\"><embed src=\"b.html\">", "<div>a<span style=\"height: 1px; width: 1px; display: inline-block\"></span></div></div>")]
    public void ContentStays(string markup, string expected)
    {
        Assert.Equal(RootStart + expected, Copy(markup, false));
    }

    [Fact]
    public void OutermostElementsKeepTheirAttributes()
    {
        const string Markup = "<html class=\"a\" lang=\"en\"><body id=\"b\" class=\"c\" bgcolor=\"red\" style=\"margin: 0\">d</body></html>";
        const string Expected = "<style class=\"htmlcontrol-sheet\">.htmlcontrol-original-1 > div {background-color: #ff0000}\n</style>"
            + "<div class=\"htmlcontrol-original-1 a\" lang=\"en\" style=\"" + Isolation + "\"><div id=\"b\" class=\"c\" style=\"margin: 0\">d</div></div>";
        Assert.Equal(Expected, Copy(Markup, false));
    }

    [Fact]
    public void StyleSheetsApplyToTheCopy()
    {
        const string Markup = "<style media=\"screen\">p { color: red }</style><style>/* nothing */</style><p>a</p>";
        const string Expected = "<style class=\"htmlcontrol-sheet\" media=\"screen\">.htmlcontrol-original-1 p { color: red }\n</style>";
        Assert.Equal(Expected + RootStart + "<div><p>a</p></div></div>", Copy(Markup, false));
    }

    // Each copy in a copy has a number of its own.
    [Fact]
    public void OriginalsCanContainOthers()
    {
        var first = Copy("<style>p { color: red }</style><p>a</p>", false);
        var second = Copy("<style>p { color: blue }</style><p>b</p>" + first, false);
        Assert.Contains(".htmlcontrol-original-2 p { color: blue }", second);
        Assert.Contains(".htmlcontrol-original-2 .htmlcontrol-original-1 p { color: red }", second);
        Assert.Contains("<div class=\"htmlcontrol-original-2\"", second);
        Assert.Contains("<div class=\"htmlcontrol-original-1\"", second);
    }

    // Saving and loading a message must never change it, however often that happens.
    [Fact]
    public void DraftsStay()
    {
        var content = CreateCopy("<!DOCTYPE html><style>p { color: red }</style><p>a</p>", false);
        var message = ReplyMarkup.Create(content, "b", false, []);
        Assert.Contains("<head><meta charset=\"utf-8\"><style class=\"htmlcontrol-sheet\">.htmlcontrol-original-1 p { color: red }\n</style></head>", message);
        var draft = DocumentMarkup.Create(CreateCopy(message, true));
        Assert.Equal(message, draft);
    }

    // The rules of a message from another program would affect the text around the quote.
    [Fact]
    public void DraftsFromElsewhereBecomeOnePart()
    {
        const string Markup = "<style>p { color: red }</style><p>a</p>";
        Assert.Equal(Copy(Markup, false), Copy(Markup, true));
        Assert.Equal("<p>a</p>", Copy("<p>a</p>", true));
    }

    private static string Copy(string markup, bool isDraft)
    {
        return CreateCopy("<!DOCTYPE html>" + markup, isDraft).InnerHtml;
    }

    private static DocumentFragment CreateCopy(string markup, bool isDraft)
    {
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(markup, TestContext.Current.CancellationToken).Document;
        document.Address = "https://a.example/";
        using var renderer = new PageRenderer(document, new StyleEnvironment(new MediaEnvironment()));
        renderer.Styles.Update(TestContext.Current.CancellationToken);
        return OriginalCopier.CreateCopy(renderer.Styles, renderer.Images.Selector, isDraft, TestContext.Current.CancellationToken);
    }
}
