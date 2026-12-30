using System.Linq;
using HyperText.Dom;
using HyperText.Editing.Images;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Editing.Tests.Images;

public sealed class ImageAddressesTests
{
    [Theory]
    [InlineData("<img src=\"a\">", "<img src=\"new:a\">")]
    [InlineData("<img src=\"a\" srcset=\"a 2x\">", "<img src=\"new:a\" srcset=\"new:a 2x\">")]
    [InlineData("<table background=\"a\"></table>", "<table background=\"new:a\"></table>")]
    [InlineData("<p style=\"color: red; background: url(a) no-repeat; mso-x: 1\">b</p>", "<p style=\"color: red; background: url(&quot;new:a&quot;) no-repeat; mso-x: 1\">b</p>")]
    [InlineData("<p style=\"background-image: url('a'), url( &quot;b&quot; )\">c</p>", "<p style=\"background-image: url(&quot;new:a&quot;), url( &quot;new:b&quot; )\">c</p>")]
    // Neither text nor links nor fonts are pictures.
    [InlineData("<p style=\"font-family: 'a'; content: 'url'\">a</p>", "<p style=\"font-family: 'a'; content: 'url'\">a</p>")]
    [InlineData("<a href=\"a\">a</a><iframe src=\"a\"></iframe>", "<a href=\"a\">a</a><iframe src=\"a\"></iframe>")]
    public void ReplacesOnlyPictures(string markup, string expected)
    {
        var content = Parse(markup);
        ImageAddresses.Replace(content, static address => "new:" + address);
        Assert.Equal(expected, content.InnerHtml);
    }

    [Fact]
    public void AddressesWithoutReplacementStay()
    {
        const string Markup = "<img src=\"a\"><p style=\"background: url( a )\"></p>";
        var content = Parse(Markup);
        ImageAddresses.Replace(content, static _ => null);
        Assert.Equal(Markup, content.InnerHtml);
    }

    [Fact]
    public void EachAddressAppearsOnce()
    {
        var content = Parse("<img src=\"a\"><img src=\"a\"><p style=\"background: url(b)\"></p>");
        Assert.Equal(["a", "b"], ImageAddresses.FindAll(content).Order());
    }

    private static Element Parse(string markup)
    {
        return new HtmlParser(new HtmlParserOptions()).ParseDocument(markup, TestContext.Current.CancellationToken).Document.Body!;
    }
}
