using System;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Parsing.Tests;

// The members for markup in an XML document.
public sealed class XmlMarkupTests
{
    private const string Xhtml = "http://www.w3.org/1999/xhtml";

    private readonly Document _document;
    private readonly Element _body;

    public XmlMarkupTests()
    {
        var parser = new XmlParser(new XmlParserOptions());
        var markup = $"<html xmlns=\"{Xhtml}\"><body><p>1</p></body></html>";
        _document = parser.ParseDocument(markup, Document.XhtmlContentType, CancellationToken.None).Document;
        _body = _document.Body!;
    }

    // From the Web Platform Tests, domparsing/innerhtml-03.xhtml.
    [Theory]
    [InlineData("<xmp><span>&lt;</span></xmp>", $"<xmp xmlns=\"{Xhtml}\"><span>&lt;</span></xmp>")]
    [InlineData("&lt;", "&lt;")]
    [InlineData("<br/>", $"<br xmlns=\"{Xhtml}\" />")]
    [InlineData($"<h:br xmlns:h=\"{Xhtml}\"/>", $"<h:br xmlns:h=\"{Xhtml}\" />")]
    [InlineData("&lt;>\"'&amp;", "&lt;&gt;\"'&amp;")]
    [InlineData("&amp;lt;&amp;gt;", "&amp;lt;&amp;gt;")]
    [InlineData("\u00E0\u00D7\u2022\u2026\u00A0", "\u00E0\u00D7\u2022\u2026\u00A0")]
    [InlineData("\uD83D\uDD25", "\uD83D\uDD25")]
    [InlineData("", "")]
    public void TheContentIsReplaced(string markup, string expectedMarkup)
    {
        _body.InnerHtml = markup;
        Assert.Equal(expectedMarkup, _body.InnerHtml);
        TreeCheck.Run(_document);
    }

    [Theory]
    [InlineData("<br>")]
    [InlineData("<p>")]
    [InlineData("x</body><!--y")]
    [InlineData("<a:b/>")]
    [InlineData("&nbsp;")]
    public void InvalidMarkupChangesNothing(string markup)
    {
        var paragraph = _body.FirstElementChild!;
        CheckError(DomErrorKind.Syntax, () => _body.InnerHtml = markup);
        CheckError(DomErrorKind.Syntax, () => paragraph.OuterHtml = markup);
        CheckError(DomErrorKind.Syntax, () => paragraph.InsertAdjacentHtml(AdjacentPosition.AfterEnd, markup));
        using var range = _document.CreateRange();
        range.SetStart(_body, 0);
        CheckError(DomErrorKind.Syntax, () => range.CreateFragment(markup));
        Assert.Same(paragraph, _body.FirstElementChild);
        Assert.Equal("1", _body.TextContent);
    }

    // From the Web Platform Tests, domparsing/innerhtml-01.xhtml.
    [Fact]
    public void ATreeThatIsNotXmlCannotBeRead()
    {
        var other = _document.CreateElement("test:test");
        _body.AppendChild(other);
        CheckError(DomErrorKind.InvalidState, () => _ = _body.InnerHtml);
        CheckError(DomErrorKind.InvalidState, () => _ = _body.OuterHtml);
        Assert.Equal("", other.InnerHtml);

        _body.TextContent = "\f";
        CheckError(DomErrorKind.InvalidState, () => _ = _body.InnerHtml);
    }

    [Fact]
    public void MarkupIsInsertedAtTheEdges()
    {
        var paragraph = _body.FirstElementChild!;
        paragraph.InsertAdjacentHtml(AdjacentPosition.BeforeBegin, "<b/>");
        paragraph.InsertAdjacentHtml(AdjacentPosition.AfterBegin, "<i/>");
        paragraph.InsertAdjacentHtml(AdjacentPosition.BeforeEnd, "<u/>");
        paragraph.InsertAdjacentHtml(AdjacentPosition.AfterEnd, "<s/>");
        Assert.Equal($"<body xmlns=\"{Xhtml}\"><b></b><p><i></i>1<u></u></p><s></s></body>", _body.OuterHtml);
        paragraph.OuterHtml = "a<hr/>";
        Assert.Equal($"<body xmlns=\"{Xhtml}\"><b></b>a<hr /><s></s></body>", _body.OuterHtml);

        var root = _document.DocumentElement!;
        CheckError(DomErrorKind.NoModificationAllowed, () => root.InsertAdjacentHtml(AdjacentPosition.BeforeBegin, "<b/>"));

        // Unlike in HTML, the element html is an ordinary one.
        root.InnerHtml = "<p/>";
        Assert.Equal(HtmlTag.P, root.FirstElementChild!.Tag);
        TreeCheck.Run(_document);
    }

    // From the Web Platform Tests, domparsing/createContextualFragment-xhtml.xhtml.
    [Theory]
    [InlineData($"<body xmlns='{Xhtml}'><p>Hello</p></body>", "| <p>\n|   \"Hello\"")]
    [InlineData("<html><head><title>hi</title></head><body><div>a</div></body></html>", "| <title>\n|   \"hi\"\n| <div>\n|   \"a\"")]
    [InlineData("<html><html><body><p>1</p></body></html>2</html>3", "| <p>\n|   \"1\"\n| \"2\"\n| \"3\"")]
    [InlineData("<html xmlns='urn:x'><head/></html>", "| <{urn:x} html>\n|   xmlns xmlns=\"urn:x\"\n|   <{urn:x} head>")]
    [InlineData("<div><body/></div>", "| <div>\n|   <body>")]
    [InlineData("<html/>", "")]
    public void ARangeIgnoresTheFrameOfAPage(string markup, string expectedTree)
    {
        using var range = _document.CreateRange();
        range.SetStart(_document.DocumentElement!, 0);
        Assert.Equal(expectedTree, TreeLog.Describe(range.CreateFragment(markup)));
    }

    [Fact]
    public void OtherMembersAlwaysUseHtml()
    {
        _body.SetHtml("<p>1<br>&nbsp;");
        Assert.Equal("<p>1<br>&nbsp;</p>", _body.GetHtml(new HtmlSerializerOptions()));
        Assert.Equal($"<p xmlns=\"{Xhtml}\">1<br />\u00A0</p>", _body.InnerHtml);
    }

    [Fact]
    public void TheContentOfATemplateIsReplaced()
    {
        _body.InnerHtml = "<template><p>1</p></template>";
        var template = Assert.IsType<TemplateElement>(_body.FirstElementChild);
        Assert.False(template.HasChildren);
        template.InnerHtml = "<b>2</b>";
        Assert.False(template.HasChildren);
        Assert.Equal($"<b xmlns=\"{Xhtml}\">2</b>", template.InnerHtml);
        Assert.Equal($"<template xmlns=\"{Xhtml}\"><b>2</b></template>", _body.InnerHtml);
        TreeCheck.Run(_document);
    }

    private static void CheckError(DomErrorKind kind, Action action)
    {
        Assert.Equal(kind, Assert.Throws<DomException>(action).Kind);
    }
}
