using System.Text;
using System.Threading;
using HyperText.Dom;
using Xunit;

namespace HyperText.Parsing.Tests;

// Most cases are from the Web Platform Tests, domparsing/XMLSerializer-serializeToString.html and
// domparsing/xml-serialization.xhtml.
public sealed class XmlSerializerTests
{
    private const string XhtmlDeclaration = "xmlns=\"http://www.w3.org/1999/xhtml\"";

    private readonly Document _page = new();

    [Theory]
    [InlineData("<root><child1>value1</child1></root>", null)]
    [InlineData("<html><head></head><body><div></div><span></span></body></html>", "<html><head/><body><div/><span/></body></html>")]
    [InlineData("<root xmlns=\"urn:bar\"><outer xmlns=\"\"><inner>value1</inner></outer></root>", null)]
    [InlineData("<root><child xmlns=\"\"/></root>", "<root><child/></root>")]
    [InlineData("<root xmlns=\"\"><child xmlns=\"\"/></root>", "<root><child/></root>")]
    [InlineData("<root xmlns=\"u1\"><child xmlns=\"u1\"/></root>", "<root xmlns=\"u1\"><child/></root>")]
    [InlineData("<root attr=\"&lt;\"/>", null)]
    [InlineData("<root attr=\">\"/>", "<root attr=\"&gt;\"/>")]
    [InlineData("<root attr='\"'/>", "<root attr=\"&quot;\"/>")]
    [InlineData("<root attr=\"'\"/>", null)]
    [InlineData("<root attr=\"&#9;&#10;&#13;\"/>", null)]
    [InlineData("<root>&#13;&amp;&lt;></root>", "<root>\r&amp;&lt;&gt;</root>")]
    [InlineData("<root><child/></root>", null)]
    [InlineData("<root xmlns=\"u1\"><p:child xmlns:p=\"u1\"/></root>", "<root xmlns=\"u1\"><child xmlns:p=\"u1\"/></root>")]
    [InlineData("<root xmlns:x=\"uri1\"><table xmlns=\"uri1\"></table></root>", "<root xmlns:x=\"uri1\"><x:table xmlns=\"uri1\"/></root>")]
    [InlineData("<p:a xmlns:p=\"u1\" p:b=\"1\"><p:c/></p:a>", null)]
    [InlineData("<a xml:lang=\"en\"/>", null)]
    [InlineData("<a><?b c?><!--d--><![CDATA[<e>]]></a>", null)]
    [InlineData("<!--a--><!DOCTYPE b PUBLIC \"c\" \"d\"><?e f?><b/>", null)]
    [InlineData("<root><htmlDefn><![CDATA[<div><![CDATA[  Just Rubbish Data $#$^#^$ ]]]]><![CDATA[></div><div></div>]]></htmlDefn></root>", null)]
    public void ParsedMarkupIsWrittenAgain(string markup, string? expectedMarkup)
    {
        var document = Parse(markup);
        Assert.Equal(expectedMarkup ?? markup, XmlSerializer.Serialize(document));
        Assert.Equal(expectedMarkup ?? markup, XmlSerializer.Serialize(document, true));
    }

    [Fact]
    public void MarkupFollowsExistingText()
    {
        var root = Parse("<a><b/>c</a>").DocumentElement!;
        var output = new StringBuilder("text ");
        XmlSerializer.Serialize(root, output);
        XmlSerializer.Serialize(root.FirstChild!, output, true);
        Assert.Equal("text <a><b/>c</a><b/>", output.ToString());
        Assert.Throws<DomException>(() => XmlSerializer.Serialize(_page.CreateComment("--"), output, true));
    }

    [Fact]
    public void ElementsGetTheDeclarationsTheyNeed()
    {
        var root = Parse("<root><child1>value1</child1></root>").DocumentElement!;
        var other = root.Document.CreateElementWithNamespace("urn:foo", "another");
        var child = root.FirstElementChild!;
        root.ReplaceChild(other, child);
        other.AppendChild(child);
        Assert.Equal("<root><another xmlns=\"urn:foo\"><child1 xmlns=\"\">value1</child1></another></root>", XmlSerializer.Serialize(root));

        root = Parse("<root xmlns:p1=\"u1\"><child xmlns:p2=\"u1\"/></root>").DocumentElement!;
        var second = root.Document.CreateElementWithNamespace("u1", "child2");
        second.AppendChild(root.Document.CreateElementWithNamespace("u1", "grandchild"));
        root.FirstElementChild!.AppendChild(second);
        Assert.Equal("<root xmlns:p1=\"u1\"><child xmlns:p2=\"u1\"><p2:child2><p2:grandchild/></p2:child2></child></root>", XmlSerializer.Serialize(root));

        root = Parse("<root/>").DocumentElement!;
        var xmlElement = root.Document.CreateElementWithNamespace(NamespaceUris.Xml, "foo");
        xmlElement.AppendChild(root.Document.CreateElementWithNamespace(NamespaceUris.Xml, "bar"));
        root.AppendChild(xmlElement);
        Assert.Equal("<root><xml:foo><xml:bar/></xml:foo></root>", XmlSerializer.Serialize(root));
    }

    [Fact]
    public void WrongDeclarationsAreLeftOut()
    {
        var root = Parse("<root xmlns=\"uri1\"/>").DocumentElement!;
        AddChild(root, null, "child", "FAIL1");
        AddChild(root, "uri2", "child2", "FAIL2");
        AddChild(root, "uri1", "child3", "FAIL3");
        AddChild(root, "uri4", "child4", "uri4");
        AddChild(root, null, "child5", "");
        const string ExpectedMarkup = "<root xmlns=\"uri1\"><child xmlns=\"\"/><child2 xmlns=\"uri2\"/><child3/><child4 xmlns=\"uri4\"/><child5 xmlns=\"\"/></root>";
        Assert.Equal(ExpectedMarkup, XmlSerializer.Serialize(root));

        // The attribute only looks like a declaration, because its namespace is null.
        var package = Parse("<package/>").DocumentElement!;
        package.SetAttribute("xmlns", "http://www.idpf.org/2007/opf");
        var manifest = package.Document.CreateElement("manifest");
        manifest.SetAttribute("xmlns", "http://www.idpf.org/2007/opf");
        package.AppendChild(manifest);
        Assert.Equal("<package><manifest/></package>", XmlSerializer.Serialize(package));

        package = Parse("<package xmlns=\"http://www.idpf.org/2007/opf\"/>").DocumentElement!;
        package.AppendChild(manifest);
        Assert.Equal("<package xmlns=\"http://www.idpf.org/2007/opf\"><manifest xmlns=\"\"/></package>", XmlSerializer.Serialize(package));
    }

    // The standard would use the prefix of the second and the last case for two namespaces. The
    // published tests that expect this, or a generated prefix instead of the own one of the sixth
    // case, also fail in Chromium.
    [Theory]
    [InlineData("<r xmlns:xx=\"uri\"/>", "uri", "name", "<r xmlns:xx=\"uri\" xx:name=\"v\"/>")]
    [InlineData("<r xmlns:p=\"u1\" xmlns:q=\"u1\"><b xmlns:q=\"u2\"/></r>", "u1", "name", "<r xmlns:p=\"u1\" xmlns:q=\"u1\"><b xmlns:q=\"u2\" p:name=\"v\"/></r>")]
    [InlineData("<r xmlns:xx=\"uri\"><b/></r>", "uri", "name", "<r xmlns:xx=\"uri\"><b xx:name=\"v\"/></r>")]
    [InlineData("<r xmlns:x0=\"uri\" xmlns:x2=\"uri\"><b xmlns:x1=\"uri\"/></r>", "uri", "name", "<r xmlns:x0=\"uri\" xmlns:x2=\"uri\"><b xmlns:x1=\"uri\" x1:name=\"v\"/></r>")]
    [InlineData("<r xmlns:xx=\"uri\"/>", "uri", "p:name", "<r xmlns:xx=\"uri\" xx:name=\"v\"/>")]
    [InlineData("<r xmlns:xx=\"uri\"/>", "uri2", "p:name", "<r xmlns:xx=\"uri\" xmlns:p=\"uri2\" p:name=\"v\"/>")]
    [InlineData("<r xmlns:xx=\"uri\"/>", "uri2", "xx:name", "<r xmlns:xx=\"uri\" xmlns:ns1=\"uri2\" ns1:name=\"v\"/>")]
    [InlineData("<r xmlns:p=\"uri1\"><b/></r>", "uri2", "p:name", "<r xmlns:p=\"uri1\"><b xmlns:ns1=\"uri2\" ns1:name=\"v\"/></r>")]
    [InlineData("<r xmlns=\"uri\"/>", "uri", "name", "<r xmlns=\"uri\" xmlns:ns1=\"uri\" ns1:name=\"v\"/>")]
    [InlineData("<r/>", NamespaceUris.XLink, "href", "<r xmlns:ns1=\"http://www.w3.org/1999/xlink\" ns1:href=\"v\"/>")]
    [InlineData("<r/>", NamespaceUris.XLink, "xl:type", "<r xmlns:xl=\"http://www.w3.org/1999/xlink\" xl:type=\"v\"/>")]
    [InlineData("<r xmlns:ns2=\"uri2\"><b xmlns:ns1=\"uri1\"/></r>", "uri3", "name", "<r xmlns:ns2=\"uri2\"><b xmlns:ns1=\"uri1\" xmlns:ns3=\"uri3\" ns3:name=\"v\"/></r>")]
    public void AttributesGetAPrefix(string markup, string uri, string name, string expectedMarkup)
    {
        var root = Parse(markup).DocumentElement!;
        var element = root.FirstElementChild ?? root;
        element.SetAttributeWithNamespace(uri, name, "v");
        Assert.Equal(expectedMarkup, XmlSerializer.Serialize(root));
    }

    [Fact]
    public void PrefixesAreGeneratedInOrder()
    {
        var root = Parse("<root><child1/><child2/></root>").DocumentElement!;
        root.FirstElementChild!.SetAttributeWithNamespace("uri1", "attr1", "value1");
        root.FirstElementChild.SetAttributeWithNamespace("uri2", "attr2", "value2");
        root.LastElementChild!.SetAttributeWithNamespace("uri3", "attr3", "value3");
        const string ExpectedMarkup = "<root><child1 xmlns:ns1=\"uri1\" ns1:attr1=\"value1\" xmlns:ns2=\"uri2\" ns2:attr2=\"value2\"/><child2 xmlns:ns3=\"uri3\" ns3:attr3=\"value3\"/></root>";
        Assert.Equal(ExpectedMarkup, XmlSerializer.Serialize(root));
    }

    [Fact]
    public void OwnDeclarationsCanBlockAPrefix()
    {
        var root = Parse("<root/>").DocumentElement!;
        root.SetAttributeWithNamespace("uri1", "p:foobar", "value1");
        root.SetAttributeWithNamespace(NamespaceUris.Xmlns, "xmlns:p", "uri2");
        Assert.Equal("<root xmlns:ns1=\"uri1\" ns1:foobar=\"value1\" xmlns:p=\"uri2\"/>", XmlSerializer.Serialize(root));

        root = root.Document.CreateElementWithNamespace("uri1", "p:root");
        root.SetAttributeWithNamespace(NamespaceUris.Xmlns, "xmlns:p", "uri2");
        Assert.Equal("<ns1:root xmlns:ns1=\"uri1\" xmlns:p=\"uri2\"/>", XmlSerializer.Serialize(root));

        root = root.Document.CreateElement("root");
        root.SetAttributeWithNamespace(NamespaceUris.Xmlns, "xmlns:p", "uri2");
        root.AppendChild(root.Document.CreateElementWithNamespace("uri1", "p:child"));
        Assert.Equal("<root xmlns:p=\"uri2\"><p:child xmlns:p=\"uri1\"/></root>", XmlSerializer.Serialize(root));

        root = Parse("<root xmlns=\"\" xmlns:foo=\"urn:bar\"/>").DocumentElement!;
        root.SetAttributeWithNamespace(NamespaceUris.Xmlns, "xmlns:foo", "");
        Assert.Equal("<root xmlns:foo=\"\"/>", XmlSerializer.Serialize(root));
    }

    [Fact]
    public void ElementsOfHtmlKeepTheirEndTags()
    {
        var fragment = _page.CreateFragment();
        fragment.Append(_page.CreateElement("div"));
        fragment.Append(_page.CreateElement("span"));
        Assert.Equal($"<div {XhtmlDeclaration}></div><span {XhtmlDeclaration}></span>", XmlSerializer.Serialize(fragment));

        var image = _page.CreateElement("img");
        Assert.Equal($"<img {XhtmlDeclaration} />", XmlSerializer.Serialize(image));
        image.Append(_page.CreateElement("style"));
        image.Append(_page.CreateElement("br"));
        Assert.Equal($"<img {XhtmlDeclaration}><style></style><br /></img>", XmlSerializer.Serialize(image));

        var template = _page.CreateElement("template");
        template.InnerHtml = "<p>a";
        Assert.Equal($"<template {XhtmlDeclaration}><p>a</p></template>", XmlSerializer.Serialize(template));
        Assert.Equal($"<p {XhtmlDeclaration}>a</p>", XmlSerializer.SerializeContent(template));

        var division = _page.CreateElement("div");
        division.InnerHtml = "<svg xlink:href=1 viewBox=2><g/></svg><b xmlns=3 xmlns:c=4>";
        const string ExpectedMarkup = "<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\" xlink:href=\"1\" viewBox=\"2\"><g/></svg><b xmlns=\"http://www.w3.org/1999/xhtml\" xmlns:c=\"4\"></b>";
        Assert.Equal(ExpectedMarkup, XmlSerializer.SerializeContent(division));
    }

    [Theory]
    [InlineData("--", "<!------>")]
    [InlineData("- x", "<!--- x-->")]
    [InlineData("x -", "<!--x --->")]
    [InlineData("-->", "<!---->-->")]
    public void CommentsAreNotChanged(string data, string expectedMarkup)
    {
        Assert.Equal(expectedMarkup, XmlSerializer.Serialize(_page.CreateComment(data)));
    }

    [Theory]
    [InlineData("", "", "<!DOCTYPE html>")]
    [InlineData("a", "", "<!DOCTYPE html PUBLIC \"a\">")]
    [InlineData("", "a", "<!DOCTYPE html SYSTEM \"a\">")]
    [InlineData("a", "b", "<!DOCTYPE html PUBLIC \"a\" \"b\">")]
    [InlineData("'", "'", "<!DOCTYPE html PUBLIC \"'\" \"'\">")]
    [InlineData("\"", "\"", "<!DOCTYPE html PUBLIC \"\"\" \"\"\">")]
    public void DoctypesHaveTheirIdentifiers(string publicId, string systemId, string expectedMarkup)
    {
        var doctype = _page.Implementation.CreateDocumentType("html", publicId, systemId);
        Assert.Equal(expectedMarkup, XmlSerializer.Serialize(doctype));
    }

    [Theory]
    [InlineData("a", "", "<?a ?>")]
    [InlineData("a", "b", "<?a b?>")]
    [InlineData("xml", "b", "<?xml b?>")]
    [InlineData("x:y", "b", "<?x:y b?>")]
    public void InstructionsAreNotChanged(string target, string data, string expectedMarkup)
    {
        Assert.Equal(expectedMarkup, XmlSerializer.Serialize(_page.CreateProcessingInstruction(target, data)));
    }

    [Fact]
    public void AnAttributeAloneIsNoMarkup()
    {
        Assert.Equal("", XmlSerializer.Serialize(_page.CreateAttribute("foobar")));
    }

    [Fact]
    public void SomeTreesAreNotPossibleInXml()
    {
        CheckImpossible(_page);
        CheckImpossible(_page.CreateComment("a--b"));
        CheckImpossible(_page.CreateComment("a-"));
        CheckImpossible(_page.CreateComment("\u0001"));
        CheckImpossible(_page.CreateText("\f"));
        CheckImpossible(_page.CreateText("\uD800"));
        CheckImpossible(_page.CreateProcessingInstruction("XML", ""));
        CheckImpossible(_page.CreateProcessingInstruction("a:b", ""));
        CheckImpossible(_page.Implementation.CreateDocumentType("a", "\u00E4", ""));
        CheckImpossible(_page.Implementation.CreateDocumentType("a", "", "\"'"));
        CheckImpossible(_page.CreateElement("a:b"));
        CheckImpossible(CreateElement("onclick(", "1"));
        CheckImpossible(CreateElement("xmlns", "http://www.w3.org/1999/xhtml"));
        CheckImpossible(CreateElement("a", "\u0000"));
        var element = _page.CreateElement("a");
        element.SetAttributeWithNamespace(NamespaceUris.Xmlns, "xmlns:b", "");
        CheckImpossible(element);
    }

    private Element CreateElement(string attributeName, string value)
    {
        var element = _page.CreateElement("a");
        element.SetAttribute(attributeName, value);
        return element;
    }

    private static void CheckImpossible(Node node)
    {
        var error = Assert.Throws<DomException>(() => XmlSerializer.Serialize(node, true));
        Assert.Equal(DomErrorKind.InvalidState, error.Kind);

        // If the check is off, there is always a result.
        Assert.NotNull(XmlSerializer.Serialize(node));
    }

    private static void AddChild(Element parent, string? uri, string name, string declaration)
    {
        var child = parent.Document.CreateElementWithNamespace(uri, name);
        child.SetAttributeWithNamespace(NamespaceUris.Xmlns, "xmlns", declaration);
        parent.AppendChild(child);
    }

    private static Document Parse(string markup)
    {
        var parser = new XmlParser(new XmlParserOptions());
        var result = parser.ParseDocument(markup, Document.XmlContentType, CancellationToken.None);
        Assert.Null(result.Error);
        return result.Document;
    }
}
