using System;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Dom.Tests;

// The methods that create an element together with its attributes.
public sealed class ElementCreationTests
{
    private readonly Document _document = new();

    [Fact]
    public void AnElementHasItsAttributesFromTheStart()
    {
        var link = _document.CreateElement(HtmlTag.A, new(HtmlAttribute.Href, "/a?b&c"), new(_document.GetAttributeName("data-x"), ""));
        Assert.Equal("""<a href="/a?b&amp;c" data-x=""></a>""", link.OuterHtml);
        Assert.Null(link.Parent);
    }

    [Fact]
    public void EqualAttributesShareOneObject()
    {
        var first = _document.CreateElement(HtmlTag.P, new ElementAttribute(HtmlAttribute.Class, "a b"));
        var second = _document.CreateElement(ElementName.Create(HtmlTag.Div), new ElementAttribute(HtmlAttribute.Class, "a b"));
        Assert.Same(first.Attributes, second.Attributes);
        Assert.Equal(["a", "b"], second.Attributes.Classes);
    }

    [Fact]
    public void AnEmptyListIsPossible()
    {
        Assert.Same(AttributeSet.Empty, _document.CreateElement(HtmlTag.P, []).Attributes);
    }

    // The second number is beyond the limit for the simple search.
    [Theory]
    [InlineData(1)]
    [InlineData(40)]
    public void OnlyTheFirstAttributeWithANameCounts(int otherCount)
    {
        var attributes = new ElementAttribute[otherCount + 2];
        attributes[0] = new ElementAttribute(HtmlAttribute.Title, "first");
        for (var i = 1; i <= otherCount; i++)
        {
            attributes[i] = new ElementAttribute(_document.GetAttributeName($"data-{i}"), "");
        }

        attributes[^1] = new ElementAttribute(_document.GetAttributeName("title"), "second");
        var element = _document.CreateElement(HtmlTag.P, attributes);
        Assert.Equal(otherCount + 1, element.Attributes.Entries.Length);
        Assert.Equal("first", element.GetAttribute(HtmlAttribute.Title));
    }

    [Fact]
    public void AnElementOfAnotherNamespaceIsPossible()
    {
        var name = _document.GetElementName(MarkupNamespace.Svg, "rect");
        var element = _document.CreateElement(name, new ElementAttribute(HtmlAttribute.Width, "3"));
        Assert.Equal("""<rect width="3"></rect>""", element.OuterHtml);
        Assert.Same(name, element.Name);
    }

    [Fact]
    public void NamesOfHtmlAreSharedObjects()
    {
        Assert.Same(_document.GetElementName(MarkupNamespace.Html, "table"), ElementName.Create(HtmlTag.Table));
        Assert.Same(_document.GetAttributeName("href"), AttributeName.Create(HtmlAttribute.Href));
        Assert.Throws<ArgumentOutOfRangeException>(() => ElementName.Create(HtmlTag.Unknown));
        Assert.Throws<ArgumentOutOfRangeException>(() => AttributeName.Create(HtmlAttribute.Unknown));
    }
}
