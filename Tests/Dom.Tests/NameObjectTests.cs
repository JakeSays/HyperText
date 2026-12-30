using System;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class NameObjectTests
{
    [Fact]
    public void AKnownTagIsTheSameObjectInEveryDocument()
    {
        var first = new Document();
        var second = new Document();
        Assert.Same(HtmlElementNames.Table, first.GetElementName(MarkupNamespace.Html, "table"));
        Assert.Same(HtmlElementNames.Table, second.GetElementName(MarkupNamespace.Html, "table"));
        Assert.Same(SvgElementNames.ForeignObject, first.GetElementName(MarkupNamespace.Svg, "foreignObject"));
        Assert.Same(MathMlElementNames.AnnotationXml, first.GetElementName(MarkupNamespace.MathMl, "annotation-xml"));
    }

    [Fact]
    public void AnUnknownTagIsOneObjectPerDocument()
    {
        var document = new Document();
        var name = document.GetElementName(MarkupNamespace.Html, "o:p");
        Assert.Equal("o:p", name.LocalName);
        Assert.Equal(HtmlTag.Unknown, name.Tag);
        Assert.False(name.IsKnown);
        Assert.Same(name, document.GetElementName(MarkupNamespace.Html, "o:p"));

        var otherDocument = new Document();
        var otherName = otherDocument.GetElementName(MarkupNamespace.Html, "o:p");
        Assert.NotSame(name, otherName);
        Assert.Equal(name, otherName);
        Assert.Equal(name.GetHashCode(), otherName.GetHashCode());
    }

    [Fact]
    public void TheNamespaceSeparatesEqualTags()
    {
        var document = new Document();
        Assert.NotEqual(HtmlElementNames.Title, SvgElementNames.Title);
        Assert.Equal(HtmlTag.Unknown, SvgElementNames.Title.Tag);
        Assert.NotEqual(document.GetElementName(MarkupNamespace.Html, "custom"), document.GetElementName(MarkupNamespace.Svg, "custom"));
    }

    [Theory]
    [InlineData(MarkupNamespace.None)]
    [InlineData(MarkupNamespace.XLink)]
    [InlineData(MarkupNamespace.Xml)]
    [InlineData(MarkupNamespace.Xmlns)]
    public void AnElementCannotBeInAnAttributeNamespace(MarkupNamespace markupNamespace)
    {
        var document = new Document();
        Assert.Throws<ArgumentOutOfRangeException>(() => document.GetElementName(markupNamespace, "a"));
    }

    [Fact]
    public void AnUnknownAttributeIsOneObjectPerDocument()
    {
        var document = new Document();
        Assert.Same(HtmlAttributeNames.Bgcolor, document.GetAttributeName("bgcolor"));

        var name = document.GetAttributeName("data-id");
        Assert.Equal(HtmlAttribute.Unknown, name.Attribute);
        Assert.Same(name, document.GetAttributeName("data-id"));

        var otherDocument = new Document();
        Assert.Equal(name, otherDocument.GetAttributeName("data-id"));
    }

    [Fact]
    public void AForeignAttributeKeepsItsPrefix()
    {
        Assert.Equal("xlink:href", ForeignAttributeNames.XLinkHref.QualifiedName);
        Assert.Equal("href", ForeignAttributeNames.XLinkHref.LocalName);
        Assert.Equal("xmlns", ForeignAttributeNames.Xmlns.QualifiedName);
        Assert.Equal("xmlns:xlink", ForeignAttributeNames.XmlnsXLink.QualifiedName);
        Assert.NotEqual(HtmlAttributeNames.Href, ForeignAttributeNames.XLinkHref);
        Assert.NotEqual(HtmlAttributeNames.Lang, ForeignAttributeNames.XmlLang);
    }
}
