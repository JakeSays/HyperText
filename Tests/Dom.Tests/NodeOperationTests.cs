using System;
using System.Text;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class NodeOperationTests
{
    private const string Xmlns = "http://www.w3.org/2000/xmlns/";

    private readonly Document _document = new();

    [Theory]
    [InlineData(1, 2, "XY", "aXYd")]
    [InlineData(0, 9, "", "")]
    [InlineData(4, 0, "e", "abcde")]
    [InlineData(2, -1, "", "ab")]
    public void TextIsReplaced(int offset, int count, string text, string expected)
    {
        var node = _document.CreateText("abcd");
        node.ReplaceText(offset, count, text);
        Assert.Equal(expected, node.Data);
        Assert.Equal(expected.Length, node.Length);
    }

    [Fact]
    public void PartsOfATextAreReadAndChanged()
    {
        var node = _document.CreateComment("abcd");
        Assert.Equal("bc", node.GetText(1, 2));
        Assert.Equal("cd", node.GetText(2, 9));
        node.InsertText(1, "x");
        node.DeleteText(3, 1);
        node.AppendText("y");
        Assert.Equal("axbdy", node.Data);
        CheckError(DomErrorKind.IndexSize, () => node.GetText(6, 0));
        CheckError(DomErrorKind.IndexSize, () => node.ReplaceText(-1, 0, ""));
        node.NodeValue = null;
        Assert.Equal("", node.TextContent);
    }

    [Fact]
    public void ATextIsSplitInTwo()
    {
        var sample = new TreeSample("p('abcd' i)");
        var first = (Text)sample.Root.FirstChild!;
        var second = first.SplitText(1);
        Assert.Equal("p('a' 'bcd' i)", TreeSample.Describe(sample.Root));
        Assert.Same(second, first.NextSibling);
        Assert.Equal("abcd", second.WholeText);
        CheckError(DomErrorKind.IndexSize, () => first.SplitText(2));

        var detached = _document.CreateText("xy");
        Assert.Equal("y", detached.SplitText(1).Data);
        Assert.Null(detached.NextSibling);
    }

    [Fact]
    public void NeighboringTextsAreJoined()
    {
        var sample = new TreeSample("div('' 'a' 'b' '' p('c' '' 'd') !x! 'e' !y! '')");
        sample.Root.Normalize();
        Assert.Equal("div('ab' p('cd') !x! 'e' !y!)", TreeSample.Describe(sample.Root));
    }

    [Fact]
    public void ACDataSectionStaysSeparate()
    {
        var document = new Document(DocumentFormat.Xml);
        var root = document.CreateElement("p");
        root.Append("a", document.CreateCDataSection("b"), "c");
        root.Normalize();
        Assert.Equal(3, root.GetLength());
        Assert.Equal("abc", root.TextContent);
        Assert.Equal("#cdata-section", root.FirstChild!.NextSibling!.NodeName);
        Assert.IsType<CDataSection>(((Text)root.FirstChild!.NextSibling!).SplitText(1));
        CheckError(DomErrorKind.InvalidCharacter, () => document.CreateCDataSection("a]]>"));
        CheckError(DomErrorKind.NotSupported, () => _document.CreateCDataSection("a"));
    }

    [Fact]
    public void ACopyIsEqualButSeparate()
    {
        var sample = new TreeSample("div(p('a' !b!) i)");
        var root = (Element)sample.Root;
        root.ClassName = "x";
        var copy = root.Clone(true);
        Assert.True(root.IsEqualTo(copy));
        Assert.NotSame(root, copy);
        Assert.Null(copy.Parent);
        Assert.Equal("div[class=x](p('a' !b!) i)", TreeSample.Describe(copy));
        Assert.Equal("div[class=x]", TreeSample.Describe(root.Clone(false)));
        copy.FirstChild!.TextContent = "z";
        Assert.False(root.IsEqualTo(copy));
        Assert.Equal("a", root.TextContent);
    }

    [Fact]
    public void ACopyIncludesTemplatesAndClonableShadowRoots()
    {
        var template = (TemplateElement)_document.CreateElement("template");
        template.Contents.Append("a", _document.CreateElement("template"));
        var copy = (TemplateElement)template.Clone(true);
        Assert.Equal("#('a' template)", TreeSample.Describe(copy.Contents));
        Assert.Same(copy, copy.Contents.Host);
        Assert.False(((TemplateElement)template.Clone(false)).Contents.HasChildren);

        var host = _document.CreateElement("div");
        host.AttachShadowUnchecked(new ShadowRootOptions(ShadowRootMode.Open, isClonable: true), false).Append(new TreeSample("p('s' b(i))", _document).Root);
        Assert.Equal("#(p('s' b(i)))", TreeSample.Describe(((Element)host.Clone(false)).ShadowRoot!));
        CheckError(DomErrorKind.NotSupported, () => host.ShadowRoot!.Clone(true));

        var other = _document.CreateElement("div");
        other.AttachShadowUnchecked(new ShadowRootOptions(ShadowRootMode.Open), false);
        Assert.Null(((Element)other.Clone(true)).ShadowRoot);
    }

    [Fact]
    public void ACopyOfADocumentIsADocument()
    {
        _document.Append(_document.CreateDocumentType("html", "a", "b"), _document.CreateElement("html"));
        var copy = (Document)_document.Clone(true);
        Assert.True(copy.IsEqualTo(_document));
        Assert.Same(copy, copy.DocumentElement!.Document);
        Assert.False(((Document)_document.Clone(false)).HasChildren);
    }

    [Fact]
    public void ACopyOfADocumentKeepsItsOrigin()
    {
        _document.Address = "https://example.com/a";
        _document.Encoding = Encoding.Latin1;
        var copy = (Document)_document.Clone(false);
        Assert.Equal("https://example.com/a", copy.Address);
        Assert.Same(Encoding.Latin1, copy.Encoding);
    }

    [Fact]
    public void ANodeComesFromAnotherDocument()
    {
        var sample = new TreeSample("div(p('a') template)");
        ((TemplateElement)sample.Find(HtmlTag.Template)).Contents.Append("t");
        var copy = _document.ImportNode(sample.Root, true);
        Assert.Same(_document, copy.FirstChild!.Document);
        Assert.Same(sample.Document, sample.Root.Document);
        CheckError(DomErrorKind.NotSupported, () => _document.ImportNode(sample.Document, true));

        var paragraph = sample.Find(HtmlTag.P);
        Assert.Same(paragraph, _document.AdoptNode(paragraph));
        Assert.Null(paragraph.Parent);
        Assert.Same(_document, paragraph.FirstChild!.Document);
        CheckError(DomErrorKind.NotSupported, () => _document.AdoptNode(sample.Document));

        // After an insertion, the node belongs to the new document automatically.
        var template = (TemplateElement)sample.Find(HtmlTag.Template);
        paragraph.AppendChild(template);
        Assert.Same(_document, template.Contents.FirstChild!.Document);
    }

    [Fact]
    public void EqualityLooksAtEveryPart()
    {
        CheckEquality(true, _document.CreateText("a"), _document.CreateText("a"));
        CheckEquality(false, _document.CreateText("a"), _document.CreateComment("a"));
        CheckEquality(false, _document.CreateText("a"), _document.CreateText("b"));
        CheckEquality(false, _document.CreateElement("p"), _document.CreateElement("b"));
        CheckEquality(false, _document.CreateElement("p"), _document.CreateElementWithNamespace("urn:x", "p"));
        CheckEquality(false, _document.CreateElementWithNamespace("urn:x", "a:p"), _document.CreateElementWithNamespace("urn:x", "b:p"));
        CheckEquality(false, _document.CreateDocumentType("a", "b", "c"), _document.CreateDocumentType("a", "b", "d"));
        CheckEquality(false, _document.CreateProcessingInstruction("a", "b"), _document.CreateProcessingInstruction("c", "b"));
        CheckEquality(false, new TreeSample("p(b)").Root, new TreeSample("p(b b)").Root);
        CheckEquality(false, new TreeSample("p(b(i) i)").Root, new TreeSample("p(b(i i))").Root);

        // The order of the attributes and their prefixes do not matter.
        var first = _document.CreateElement("p");
        first.SetAttribute("a", "1");
        first.SetAttributeWithNamespace("urn:x", "x:b", "2");
        var second = _document.CreateElement("p");
        second.SetAttributeWithNamespace("urn:x", "y:b", "2");
        second.SetAttribute("a", "1");
        CheckEquality(true, first, second);
        second.SetAttribute("a", "2");
        CheckEquality(false, first, second);
        Assert.False(first.IsEqualTo(null));
    }

    [Fact]
    public void PositionsInTheTreeAreCompared()
    {
        var sample = new TreeSample("div(p(b) i)");
        var paragraph = sample.Find(HtmlTag.P);
        var bold = sample.Find(HtmlTag.B);
        var italic = sample.Find(HtmlTag.I);
        Assert.Equal(TreePositions.Same, bold.ComparePosition(bold));
        Assert.Equal(TreePositions.Following, bold.ComparePosition(italic));
        Assert.Equal(TreePositions.Preceding, italic.ComparePosition(bold));
        Assert.Equal(TreePositions.Contains | TreePositions.Preceding, bold.ComparePosition(paragraph));
        Assert.Equal(TreePositions.ContainedBy | TreePositions.Following, sample.Root.ComparePosition(bold));

        // The order of separate trees is arbitrary, but it does not change.
        var other = new TreeSample("p").Root;
        var position = bold.ComparePosition(other);
        Assert.True(position.HasFlag(TreePositions.Disconnected));
        Assert.Equal(position, bold.ComparePosition(other));
        Assert.NotEqual(position, other.ComparePosition(bold));
    }

    [Fact]
    public void NodesKnowTheirNeighborsAndRoots()
    {
        var sample = new TreeSample("div('a' p 'b' i 'c')");
        var root = (Element)sample.Root;
        var paragraph = sample.Find(HtmlTag.P);
        var italic = sample.Find(HtmlTag.I);
        Assert.Same(paragraph, root.FirstElementChild);
        Assert.Same(italic, root.LastElementChild);
        Assert.Same(italic, paragraph.NextElementSibling);
        Assert.Same(paragraph, italic.PreviousElementSibling);
        Assert.Null(paragraph.PreviousElementSibling);
        Assert.Null(italic.NextElementSibling);
        Assert.Same(root, italic.ParentElement);
        Assert.False(root.IsConnected);

        var host = sample.Document.CreateElement("div");
        sample.Document.AppendChild(host);
        var shadowRoot = host.AttachShadowUnchecked(new ShadowRootOptions(ShadowRootMode.Closed), false);
        shadowRoot.AppendChild(root);
        Assert.True(root.IsConnected);
        Assert.Same(shadowRoot, root.GetRoot());
        Assert.Same(sample.Document, root.GetRootWithHosts());
        Assert.False(host.Contains(root));
    }

    [Theory]
    [InlineData("1a")]
    [InlineData("a b")]
    [InlineData("")]
    [InlineData("a?")]
    public void AnInstructionNeedsAName(string target)
    {
        CheckError(DomErrorKind.InvalidCharacter, () => _document.CreateProcessingInstruction(target, ""));
    }

    [Fact]
    public void TheAttributesOfAnInstructionAreChanged()
    {
        var instruction = _document.CreateProcessingInstruction("a", "x='1' y=\"2\"");
        instruction.SetAttribute("y", "<\"&");
        Assert.Equal("x=\"1\" y=\"&lt;&quot;&amp;\"", instruction.Data);
        Assert.Equal("<\"&", instruction.GetAttribute("y"));
        instruction.RemoveAttribute("x");
        instruction.ToggleAttribute("z");
        Assert.True(instruction.HasAttribute("z"));
        instruction.ToggleAttribute("y");
        instruction.ToggleAttribute("z", true);
        Assert.Equal("z=\"\"", instruction.Data);
        instruction.Data = "no attributes";
        Assert.Empty(instruction.Attributes);
        CheckError(DomErrorKind.InvalidCharacter, () => instruction.SetAttribute("a b", ""));
        CheckError(DomErrorKind.InvalidCharacter, () => _document.CreateProcessingInstruction("a", "?>"));
    }

    [Fact]
    public void ANamespaceDeclarationHasItsOwnNamespace()
    {
        var element = _document.CreateElement("p");
        element.SetAttributeWithNamespace(Xmlns, "xmlns", "urn:x");
        Assert.Equal("urn:x", element.GetAttributeWithNamespace(Xmlns, "xmlns"));
        Assert.Null(element.GetAttributeWithNamespace(null, "xmlns"));
    }

    private static void CheckEquality(bool expected, Node first, Node second)
    {
        Assert.Equal(expected, first.IsEqualTo(second));
        Assert.Equal(expected, second.IsEqualTo(first));
    }

    private static void CheckError(DomErrorKind expected, Action action)
    {
        Assert.Equal(expected, Assert.Throws<DomException>(action).Kind);
    }
}
