using Xunit;

namespace HyperText.Dom.Tests;

public sealed class DomImplementationTests
{
    private readonly Document _document = new();

    [Fact]
    public void AnHtmlDocumentHasAHeadAndABody()
    {
        var created = _document.Implementation.CreateHtmlDocument("a");
        Assert.Equal(DocumentFormat.Html, created.Format);
        Assert.Equal("text/html", created.ContentType);
        Assert.Equal("html", created.DocumentType!.Name);
        Assert.Equal("a", created.Head!.TextContent);
        Assert.False(created.Body!.HasChildren);
        Assert.Same(_document.Microtasks, created.Microtasks);
        Assert.False(_document.Implementation.CreateHtmlDocument().Head!.HasChildren);
        Assert.Same(_document.Implementation, _document.Implementation);
    }

    [Theory]
    [InlineData("http://www.w3.org/1999/xhtml", "application/xhtml+xml", "http://www.w3.org/1999/xhtml")]
    [InlineData("http://www.w3.org/2000/svg", "image/svg+xml", null)]
    [InlineData("urn:x", "application/xml", null)]
    [InlineData(null, "application/xml", null)]
    public void TheNamespaceDecidesTheContentType(string? address, string contentType, string? elementAddress)
    {
        var created = _document.Implementation.CreateDocument(address, "Root");
        Assert.Equal(DocumentFormat.Xml, created.Format);
        Assert.Equal(contentType, created.ContentType);
        Assert.Equal("Root", created.DocumentElement!.Name.LocalName);
        Assert.Equal(address, created.DocumentElement.Name.NamespaceAddress);

        var element = created.CreateElement("Div");
        Assert.Equal(elementAddress, element.Name.NamespaceAddress);
        Assert.Equal("Div", element.NodeName);
        Assert.Equal(contentType, ((Document)created.Clone(false)).ContentType);
    }

    [Fact]
    public void AnXmlDocumentCanTakeADoctype()
    {
        var doctype = _document.Implementation.CreateDocumentType("svg", "a", "b");
        Assert.Same(_document, doctype.Document);
        var created = _document.Implementation.CreateDocument(null, "", doctype);
        Assert.Same(doctype, created.FirstChild);
        Assert.Same(created, doctype.Document);
        Assert.Null(created.DocumentElement);

        var error = Assert.Throws<DomException>(() => _document.Implementation.CreateDocumentType("a b"));
        Assert.Equal(DomErrorKind.InvalidCharacter, error.Kind);
        error = Assert.Throws<DomException>(() => _document.Implementation.CreateDocument(null, "x:a"));
        Assert.Equal(DomErrorKind.Namespace, error.Kind);
    }
}
