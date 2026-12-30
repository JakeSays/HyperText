using System;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class DocumentTests
{
    private readonly Document _document = new();

    [Fact]
    public void AnEmptyDocumentHasNoParts()
    {
        Assert.Null(_document.DocumentType);
        Assert.Null(_document.DocumentElement);
        Assert.Null(_document.Head);
        Assert.Null(_document.Body);
        Assert.Equal("about:blank", _document.Address);
        Assert.Equal("about:blank", _document.BaseAddress);
        Assert.Equal(DocumentMode.NoQuirks, _document.Mode);
    }

    [Fact]
    public void ThePartsOfADocumentAreFound()
    {
        var documentType = _document.CreateDocumentType("html", "-//W3C//DTD HTML 4.01//EN", "");
        _document.AppendChildUnchecked(_document.CreateComment("first"));
        _document.AppendChildUnchecked(documentType);
        var html = Append(_document, HtmlTag.Html);
        html.AppendChildUnchecked(_document.CreateText("\n"));
        var head = Append(html, HtmlTag.Head);
        var body = Append(html, HtmlTag.Body);
        Append(html, HtmlTag.Body);

        Assert.Same(documentType, _document.DocumentType);
        Assert.Same(html, _document.DocumentElement);
        Assert.Same(head, _document.Head);
        Assert.Same(body, _document.Body);
    }

    [Fact]
    public void AFramesetCountsAsTheBody()
    {
        var html = Append(_document, HtmlTag.Html);
        Append(html, HtmlTag.Head);
        var frameset = Append(html, HtmlTag.Frameset);
        Assert.Same(frameset, _document.Body);
    }

    [Fact]
    public void OnlyAnHtmlRootHasABody()
    {
        var svg = _document.CreateElement(SvgElementNames.Svg);
        _document.AppendChildUnchecked(svg);
        Append(svg, HtmlTag.Body);
        Assert.Same(svg, _document.DocumentElement);
        Assert.Null(_document.Body);
    }

    [Fact]
    public void TheFirstBaseElementWithAnAddressCounts()
    {
        var html = Append(_document, HtmlTag.Html);
        var head = Append(html, HtmlTag.Head);
        Append(head, HtmlTag.Base);
        AppendWithAttribute(head, HtmlTag.Base, HtmlAttribute.Href, "https://example.com/a/");
        AppendWithAttribute(head, HtmlTag.Base, HtmlAttribute.Href, "https://example.com/b/");
        Assert.Equal("https://example.com/a/", _document.BaseAddress);
    }

    [Theory]
    [InlineData("x/", "https://example.com/dir/x/")]
    [InlineData("//other.example", "https://other.example/")]
    [InlineData("https://[", "https://example.com/dir/page")]
    [InlineData("data:text/html,x", "https://example.com/dir/page")]
    [InlineData("javascript:x", "https://example.com/dir/page")]
    public void TheBaseAddressRefersToTheAddressOfTheDocument(string address, string expected)
    {
        _document.Address = "https://example.com/dir/page";
        var html = _document.AppendChild(_document.CreateElement(HtmlTag.Html));
        Assert.Equal("https://example.com/dir/page", html.BaseAddress);
        var element = html.AppendChild(_document.CreateElement(HtmlTag.Base));
        element.SetAttribute(HtmlAttribute.Href, address);
        Assert.Equal(expected, html.BaseAddress);
        element.Remove();
        Assert.Equal("https://example.com/dir/page", html.BaseAddress);
        Assert.Throws<ArgumentException>(() => _document.Address = "page");
    }

    [Fact]
    public void TheBodyCanBeReplaced()
    {
        var body = (HtmlElement)_document.CreateElement(HtmlTag.Body);
        Assert.Equal(DomErrorKind.HierarchyRequest, Assert.Throws<DomException>(() => _document.Body = body).Kind);
        var html = _document.AppendChild(_document.CreateElement(HtmlTag.Html));
        _document.Body = body;
        Assert.Same(html, body.Parent);

        var frameset = (HtmlElement)_document.CreateElement(HtmlTag.Frameset);
        _document.Body = frameset;
        _document.Body = frameset;
        Assert.Same(frameset, _document.Body);
        Assert.Null(body.Parent);
        var division = (HtmlElement)_document.CreateElement(HtmlTag.Div);
        Assert.Equal(DomErrorKind.HierarchyRequest, Assert.Throws<DomException>(() => _document.Body = division).Kind);
    }

    [Fact]
    public void AnIdFindsTheFirstElementInDocumentOrder()
    {
        var html = Append(_document, HtmlTag.Html);
        var body = Append(html, HtmlTag.Body);
        var outer = Append(body, HtmlTag.Div);
        var first = AppendWithAttribute(outer, HtmlTag.Span, HtmlAttribute.Id, "target");
        AppendWithAttribute(body, HtmlTag.Div, HtmlAttribute.Id, "target");
        var template = Assert.IsType<TemplateElement>(Append(body, HtmlTag.Template));
        AppendWithAttribute(template.Contents, HtmlTag.P, HtmlAttribute.Id, "hidden");

        Assert.Same(first, _document.FindElementById("target"));
        Assert.Null(_document.FindElementById("Target"));
        Assert.Null(_document.FindElementById("hidden"));
    }

    private Element Append(ContainerNode parent, HtmlTag tag)
    {
        var element = _document.CreateElement(tag);
        parent.AppendChildUnchecked(element);
        return element;
    }

    private Element AppendWithAttribute(ContainerNode parent, HtmlTag tag, HtmlAttribute attribute, string value)
    {
        var entry = new ElementAttribute(HtmlAttributeNames.GetAttributeName(attribute), value);
        var attributes = _document.GetSharedAttributes([entry]);
        var element = _document.CreateElement(HtmlElementNames.GetElementName(tag), attributes);
        parent.AppendChildUnchecked(element);
        return element;
    }
}
