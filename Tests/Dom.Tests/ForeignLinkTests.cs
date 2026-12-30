using HyperText.Dom.Events;
using HyperText.Dom.MathMl;
using HyperText.Dom.Svg;
using Xunit;

namespace HyperText.Dom.Tests;

// Links in SVG images and in formulas.
public sealed class ForeignLinkTests
{
    private const string XLinkAddress = "http://www.w3.org/1999/xlink";

    [Theory]
    [InlineData("<svg><a id=x href=b></a></svg>", "open https://example.com/b")]
    [InlineData("<svg><a id=x xlink:href=b></a></svg>", "open https://example.com/b")]
    [InlineData("<svg><a id=x href=b xlink:href=c target=t></a></svg>", "open https://example.com/b t")]
    [InlineData("<svg><a href=b xlink:show=new><rect id=x></rect></a></svg>", "open https://example.com/b _blank")]
    [InlineData("<svg><a id=x href=b xlink:show=new target=t></a></svg>", "open https://example.com/b t")]
    [InlineData("<base target=u><svg><a id=x href=b></a></svg>", "open https://example.com/b u")]
    [InlineData("<svg><a id=x></a></svg>", "")]
    [InlineData("<svg><a id=x href='javascript:a'></a></svg>", "")]
    [InlineData("<math><a id=x href=b target=t></a></math>", "open https://example.com/b t")]
    [InlineData("<math><a href=b><mi id=x></mi></a></math>", "open https://example.com/b")]
    [InlineData("<math><a id=x></a></math>", "")]
    public void TheHostOpensLinks(string markup, string expected)
    {
        var page = new Page(markup);
        var options = new MouseEventOptions
        {
            Bubbles = true,
        };
        page.FindElement().DispatchEvent(new MouseEvent("click", options));
        Assert.Equal(expected, string.Join(", ", page.Host.Requests));
    }

    // From the test xlink-href-compat.
    [Fact]
    public void TheOldAttributeStaysTheOnlyOne()
    {
        var link = new Page("<svg><a id=x></a></svg>").FindElement<SvgAnchorElement>();
        Assert.Equal("", link.Href);
        link.SetAttributeWithNamespace(XLinkAddress, "xlink:href", "old");
        Assert.Equal("old", link.Href);
        link.Href = "changed";
        Assert.Equal("changed", link.GetAttributeWithNamespace(XLinkAddress, "href"));
        Assert.False(link.HasAttribute(HtmlAttribute.Href));

        link.SetAttribute("href", "new");
        Assert.Equal("new", link.Href);
        link.Href = "newer";
        Assert.Equal("newer", link.GetAttribute("href"));
        Assert.Equal("changed", link.GetAttributeWithNamespace(XLinkAddress, "href"));
        link.RemoveAttribute("href");
        Assert.Equal("changed", link.Href);
    }

    [Fact]
    public void AnSvgLinkHasTheUsualParts()
    {
        var link = new Page("<svg><a id=x href='https://u:p@a.example:81/b?c#d'></a></svg>").FindElement<SvgAnchorElement>();
        Assert.Equal("https://a.example:81", link.Origin);
        Assert.Equal("https:", link.Protocol);
        Assert.Equal("u", link.UserName);
        Assert.Equal("p", link.Password);
        Assert.Equal("a.example:81", link.Host);
        Assert.Equal("a.example", link.HostName);
        Assert.Equal("81", link.Port);
        Assert.Equal("/b", link.PathName);
        Assert.Equal("?c", link.Search);
        Assert.Equal("#d", link.Hash);
        link.Host = "b.example";
        link.Hash = "";
        Assert.Equal("https://u:p@b.example:81/b?c", link.Href);
        link.RemoveAttribute("href");
        link.Host = "c.example";
        Assert.Equal("", link.Href);
        Assert.Equal(":", link.Protocol);
    }

    [Fact]
    public void AChangeOfAPartKeepsTheOldAttribute()
    {
        var link = new Page("<svg><a id=x xlink:href='/b?c'></a></svg>").FindElement<SvgAnchorElement>();
        link.Search = "d";
        Assert.Equal("https://example.com/b?d", link.GetAttributeWithNamespace(XLinkAddress, "href"));
        Assert.False(link.HasAttribute(HtmlAttribute.Href));
    }

    [Fact]
    public void AFormulaCanContainALink()
    {
        var link = new Page("<math><a id=x href=b target=t hreflang=de type=text/html></a></math>").FindElement<MathMlAnchorElement>();
        Assert.Equal("https://example.com/b", link.Href);
        Assert.Equal("/b", link.PathName);
        Assert.Equal("t", link.Target);
        Assert.Equal("de", link.HrefLanguage);
        link.Href = "c";
        Assert.Equal("c", link.GetAttribute("href"));
    }

    [Theory]
    [InlineData("<svg><a id=x href=a></a></svg>", true, 0)]
    [InlineData("<svg><a id=x xlink:href=a></a></svg>", true, 0)]
    [InlineData("<svg><a id=x></a></svg>", false, 0)]
    [InlineData("<svg><rect id=x></rect></svg>", false, -1)]
    [InlineData("<svg><rect id=x tabindex=1></rect></svg>", true, 1)]
    [InlineData("<math><a id=x href=a></a></math>", true, 0)]
    [InlineData("<math><mi id=x></mi></math>", false, -1)]
    public void ALinkCanHaveTheFocus(string markup, bool isFocusable, int tabIndex)
    {
        var element = new Page(markup).FindElement();
        Assert.Equal(isFocusable, element.IsFocusable);
        Assert.Equal(tabIndex, element.TabIndex);
    }

    [Fact]
    public void AnSvgLinkHasFurtherAttributes()
    {
        var link = new Page("<svg><a id=x rel='noopener next' referrerpolicy=ORIGIN download=f></a></svg>").FindElement<SvgAnchorElement>();
        Assert.True(link.RelationList.Contains("noopener"));
        Assert.Equal("origin", link.ReferrerPolicy);
        Assert.Equal("f", link.Download);
        Assert.False(link.HasAutofocus);
        link.HasAutofocus = true;
        Assert.True(link.HasAttribute("autofocus"));
    }
}
