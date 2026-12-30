using System.Text;
using System.Threading;
using HyperText.Dom;
using Xunit;

namespace HyperText.Parsing.Tests;

// Most cases come from the Web Platform Tests for "serializing HTML fragments".
public sealed class HtmlSerializerTests
{
    private const int DeepLevelCount = 200_000;

    private readonly Document _document = new();

    [Theory]
    [InlineData("")]
    [InlineData("<a></a>")]
    [InlineData("<a b=\"c\"></a>")]
    [InlineData("<a b=\"&amp;\"></a>")]
    [InlineData("<a b=\"&nbsp;\"></a>")]
    [InlineData("<a b=\"&quot;\"></a>")]
    [InlineData("<a href=\"javascript:&quot;&lt;&gt;&quot;\"></a>")]
    [InlineData("<svg xlink:href=\"a\"></svg>")]
    [InlineData("<svg xmlns:svg=\"test\" xmlns=\"x\" xml:lang=\"en\"></svg>")]
    [InlineData("a")]
    [InlineData("&amp;")]
    [InlineData("&nbsp;")]
    [InlineData("&lt;")]
    [InlineData("&gt;")]
    [InlineData("\"")]
    [InlineData("<style><&></style>")]
    [InlineData("<script type=\"test\"><&></script>")]
    [InlineData("<xmp><&></xmp>")]
    [InlineData("<iframe><&></iframe>")]
    [InlineData("<noembed><&></noembed>")]
    [InlineData("<noframes><&></noframes>")]
    [InlineData("<noscript>&lt;&amp;&gt;</noscript>")]
    [InlineData("<!--data-->")]
    [InlineData("<?target data?>")]
    [InlineData("<a><b><c></c></b><d>e</d><f><g>h</g></f></a>")]
    [InlineData("<template><p>a</p><template>b</template></template>")]
    [InlineData("<svg><foreignObject><p>a</p></foreignObject><style>&lt;</style></svg>")]
    [InlineData("<br>a<img src=\"x\"><hr><wbr><input>")]
    [InlineData("<textarea>&lt;b&gt;</textarea>")]
    [InlineData("<o:p>a</o:p>")]
    public void MarkupStaysTheSame(string markup)
    {
        var element = _document.CreateElement(HtmlTag.Span);
        element.InnerHtml = markup;
        Assert.Equal(markup, element.InnerHtml);
        Assert.Equal($"<span>{markup}</span>", element.OuterHtml);
    }

    [Theory]
    [InlineData("area")]
    [InlineData("base")]
    [InlineData("basefont")]
    [InlineData("bgsound")]
    [InlineData("br")]
    [InlineData("col")]
    [InlineData("embed")]
    [InlineData("frame")]
    [InlineData("hr")]
    [InlineData("img")]
    [InlineData("input")]
    [InlineData("keygen")]
    [InlineData("link")]
    [InlineData("meta")]
    [InlineData("param")]
    [InlineData("source")]
    [InlineData("track")]
    [InlineData("wbr")]
    public void SomeElementsLackAnEndTag(string name)
    {
        var element = _document.CreateElement(name);
        element.Append("text", _document.CreateElement("b"));
        Assert.Equal("", element.InnerHtml);
        Assert.Equal($"<{name}>", element.OuterHtml);
        var parent = _document.CreateElement("span");
        parent.Append(element, _document.CreateElement("a"));
        Assert.Equal($"<{name}><a></a>", parent.InnerHtml);
    }

    [Theory]
    [InlineData("http://www.w3.org/XML/1998/namespace", "xml:foo", "xml:foo")]
    [InlineData("http://www.w3.org/XML/1998/namespace", "abc:foo", "xml:foo")]
    [InlineData("http://www.w3.org/2000/xmlns/", "xmlns:foo", "xmlns:foo")]
    [InlineData("http://www.w3.org/2000/xmlns/", "xmlns", "xmlns")]
    [InlineData("http://www.w3.org/1999/xlink", "x:href", "xlink:href")]
    [InlineData("fake", "abc:def", "abc:def")]
    public void NamespacesDecideTheNamesOfAttributes(string address, string name, string expected)
    {
        var element = _document.CreateElement("p");
        element.SetAttributeWithNamespace(address, name, "test");
        Assert.Equal($"<p {expected}=\"test\"></p>", element.OuterHtml);
    }

    [Fact]
    public void KnownElementsLoseTheirPrefix()
    {
        Assert.Equal("<circle></circle>", _document.CreateElementWithNamespace("http://www.w3.org/2000/svg", "svg:circle").OuterHtml);
        Assert.Equal("<x:circle></x:circle>", _document.CreateElementWithNamespace("urn:x", "x:circle").OuterHtml);
    }

    [Theory]
    [InlineData("<!DOCTYPE html>")]
    [InlineData("<!DOCTYPE html PUBLIC \"a\">")]
    [InlineData("<!DOCTYPE html PUBLIC \"a\" \"b\">")]
    [InlineData("<!DOCTYPE html SYSTEM \"b\">")]
    [InlineData("<!DOCTYPE html PUBLIC 'a\"b' \"c'd\">")]
    public void ADocumentKeepsItsDoctype(string doctype)
    {
        var markup = $"{doctype}<!--a--><html><head></head><body>b</body></html><!--c-->";
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(markup, CancellationToken.None).Document;
        Assert.Equal(markup, HtmlSerializer.Serialize(document));
    }

    [Fact]
    public void OtherNodesAreTurnedIntoMarkup()
    {
        var fragment = _document.CreateFragment();
        fragment.Append("a<", _document.CreateComment("--"), _document.CreateElement("b"));
        Assert.Equal("a&lt;<!------><b></b>", HtmlSerializer.Serialize(fragment));
        Assert.Equal("&lt;", HtmlSerializer.Serialize(_document.CreateText("<")));
        Assert.Equal("<?target ?>", HtmlSerializer.Serialize(_document.CreateProcessingInstruction("target", "")));
        Assert.Equal("", HtmlSerializer.Serialize(_document.CreateAttribute("a")));

        var output = new StringBuilder("x");
        HtmlSerializer.AppendContent(output, fragment);
        HtmlSerializer.Append(output, fragment.LastChild!);
        Assert.Equal("xa&lt;<!------><b></b><b></b>", output.ToString());
    }

    [Fact]
    public void ShadowRootsAreIncludedOnRequest()
    {
        const string Markup = "<div><template shadowrootmode=\"open\" shadowrootdelegatesfocus=\"\" shadowrootserializable=\"\" shadowrootclonable=\"\"><p><slot></slot></p></template>a</div>";
        var element = _document.CreateElement("section");
        element.SetHtmlUnsafe(Markup);
        Assert.Equal("<div>a</div>", element.InnerHtml);
        Assert.Equal(Markup, element.GetHtml(new HtmlSerializerOptions(true)));

        element.SetHtmlUnsafe("<div><template shadowrootmode=closed shadowrootslotassignment=manual shadowrootreferencetarget='&lt;a'>b</template></div>");
        var host = element.FirstElementChild!;
        Assert.Equal("<div></div>", element.GetHtml(new HtmlSerializerOptions(true)));
        const string Expected = "<template shadowrootmode=\"closed\" shadowrootslotassignment=\"manual\" shadowrootreferencetarget=\"&lt;a\">b</template>";
        Assert.Equal(Expected, host.GetHtml(new HtmlSerializerOptions(shadowRoots: [host.ShadowRoot!])));
    }

    [Fact]
    public void ScriptingDecidesAboutNoscript()
    {
        var element = _document.CreateElement("noscript");
        element.Append("<b>");
        Assert.Equal("&lt;b&gt;", element.InnerHtml);
        Assert.Equal("<b>", element.GetHtml(new HtmlSerializerOptions(isScriptingEnabled: true)));
    }

    [Fact]
    public void ADeepTreeIsTurnedIntoMarkup()
    {
        var root = _document.CreateElement("b");
        var deepest = root;
        for (var i = 1; i < DeepLevelCount; i++)
        {
            deepest = deepest.AppendChild(_document.CreateElement("b"));
        }

        Assert.Equal("<b></b>".Length * DeepLevelCount, root.OuterHtml.Length);
    }
}
