using System;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class InsertionTests
{
    private readonly Document _document = new();

    [Fact]
    public void ANodeMovesFromItsOldPlace()
    {
        var sample = new TreeSample("div(p('a') b i)");
        var root = (Element)sample.Root;
        var bold = sample.Find(HtmlTag.B);
        Assert.Same(bold, root.InsertBefore(bold, root.FirstChild));
        Assert.Equal("div(b p('a') i)", TreeSample.Describe(root));
        sample.Find(HtmlTag.P).AppendChild(bold);
        Assert.Equal("div(p('a' b) i)", TreeSample.Describe(root));

        // A node before itself or before its next sibling stays where it is.
        root.InsertBefore(root.FirstChild!, root.FirstChild);
        root.InsertBefore(root.FirstChild!, root.LastChild);
        Assert.Equal("div(p('a' b) i)", TreeSample.Describe(root));
    }

    // While nothing observes the document, a new node at the end needs fewer steps.
    [Fact]
    public void ANewNodeAtTheEndHasAllEffects()
    {
        var root = _document.CreateElement(HtmlTag.Div);
        using var range = _document.CreateRange();
        range.SetStart(root, 0);
        var changeCount = _document.ChangeCount;
        root.AppendChild(_document.CreateText("a"));
        Assert.Equal(changeCount + 1, _document.ChangeCount);
        Assert.Equal(0, range.End.Offset);

        var foreign = root.AppendChild(new Document().CreateElement(HtmlTag.B));
        Assert.Same(_document, foreign.Document);

        // The content of a template is not active.
        var template = (TemplateElement)root.AppendChild(_document.CreateElement(HtmlTag.Template));
        var inner = template.Contents.AppendChild(_document.CreateElement(HtmlTag.I));
        Assert.True(inner.BelongsToTemplate);
        root.AppendChild(inner);
        Assert.False(inner.BelongsToTemplate);
        Assert.Throws<DomException>(() => inner.AppendChild(root));
        Assert.Throws<DomException>(() => template.Contents.AppendChild(template));

        // An index that a search has created contains later elements, too.
        _document.AppendChild(root);
        Assert.Null(_document.FindElementById("x"));
        var target = root.AppendChild(_document.CreateElement(HtmlTag.P, new ElementAttribute(HtmlAttribute.Id, "x")));
        Assert.Same(target, _document.FindElementById("x"));
    }

    [Fact]
    public void AFragmentIsReplacedByItsChildren()
    {
        var sample = new TreeSample("div(p i)");
        var root = (Element)sample.Root;
        var fragment = (DocumentFragment)new TreeSample("#(b 'x')", sample.Document).Root;
        Assert.Same(fragment, root.InsertBefore(fragment, root.LastChild));
        Assert.Equal("div(p b 'x' i)", TreeSample.Describe(root));
        Assert.False(fragment.HasChildren);

        fragment.Append("y", _document.CreateElement("u"));
        root.ReplaceChild(fragment, root.FirstChild!);
        Assert.Equal("div('y' u b 'x' i)", TreeSample.Describe(root));
    }

    [Fact]
    public void NodesAndTextAreInsertedTogether()
    {
        var sample = new TreeSample("div(p b i u)");
        var root = (Element)sample.Root;
        var paragraph = sample.Find(HtmlTag.P);
        var bold = sample.Find(HtmlTag.B);
        var italic = sample.Find(HtmlTag.I);
        root.Append("end", paragraph);
        Assert.Equal("div(b i u 'end' p)", TreeSample.Describe(root));
        root.Prepend(paragraph, "start");
        Assert.Equal("div(p 'start' b i u 'end')", TreeSample.Describe(root));
        bold.Before("1", italic);
        Assert.Equal("div(p 'start' '1' i b u 'end')", TreeSample.Describe(root));
        bold.After(bold, "2", paragraph);
        Assert.Equal("div('start' '1' i b '2' p u 'end')", TreeSample.Describe(root));
        bold.ReplaceWith("3", bold, "4");
        Assert.Equal("div('start' '1' i '3' b '4' '2' p u 'end')", TreeSample.Describe(root));
        root.ReplaceChildren(bold, "5");
        Assert.Equal("div(b '5')", TreeSample.Describe(root));
        root.ReplaceChildren();
        Assert.Equal("div", TreeSample.Describe(root));
    }

    [Fact]
    public void ARepeatedNodeGoesToItsLastPlace()
    {
        var root = _document.CreateElement("div");
        var bold = _document.CreateElement("b");
        root.Append(bold, "1", bold, "2", bold, "3");
        Assert.Equal("div('1' '2' b '3')", TreeSample.Describe(root));
    }

    [Fact]
    public void AListWithADoctypeFillsADocument()
    {
        _document.Append(_document.CreateDocumentType("html", "", ""), _document.CreateComment("x"), _document.CreateElement("html"));
        Assert.NotNull(_document.DocumentType);
        Assert.Equal(HtmlTag.Html, _document.DocumentElement!.Tag);
    }

    [Fact]
    public void ANodeCannotContainItself()
    {
        var sample = new TreeSample("div(p(b))");
        var root = (Element)sample.Root;
        var bold = sample.Find(HtmlTag.B);
        CheckError(DomErrorKind.HierarchyRequest, () => bold.AppendChild(root));
        CheckError(DomErrorKind.HierarchyRequest, () => bold.AppendChild(bold));
        CheckError(DomErrorKind.HierarchyRequest, () => bold.Append("a", root));
        Assert.False(bold.CanInsertBefore(root, null));

        var template = (TemplateElement)_document.CreateElement("template");
        var inner = template.Contents.AppendChild(_document.CreateElement("p"));
        CheckError(DomErrorKind.HierarchyRequest, () => inner.AppendChild(template));
        CheckError(DomErrorKind.HierarchyRequest, () => inner.AppendChild(template.Contents));
    }

    [Fact]
    public void TheReferenceMustBeAChild()
    {
        var sample = new TreeSample("div(p(b) i)");
        var root = (Element)sample.Root;
        var bold = sample.Find(HtmlTag.B);
        var node = sample.Document.CreateText("x");
        CheckError(DomErrorKind.NotFound, () => root.InsertBefore(node, bold));
        CheckError(DomErrorKind.NotFound, () => root.ReplaceChild(node, bold));
        CheckError(DomErrorKind.NotFound, () => root.RemoveChild(bold));
        CheckError(DomErrorKind.NotFound, () => root.MoveBefore(sample.Find(HtmlTag.I), bold));
        Assert.Equal("div(p(b) i)", TreeSample.Describe(root));
    }

    [Fact]
    public void ADocumentHasOneRootAndOneDoctype()
    {
        var doctype = _document.CreateDocumentType("html", "", "");
        var root = _document.CreateElement("html");
        CheckError(DomErrorKind.HierarchyRequest, () => _document.AppendChild(_document.CreateText("a")));
        CheckError(DomErrorKind.HierarchyRequest, () => _document.AppendChild(new Document()));
        CheckError(DomErrorKind.HierarchyRequest, () => root.AppendChild(doctype));
        CheckError(DomErrorKind.HierarchyRequest, () => _document.Append(root, doctype));
        CheckError(DomErrorKind.HierarchyRequest, () => _document.Append(root, _document.CreateElement("p")));

        _document.AppendChild(root);
        CheckError(DomErrorKind.HierarchyRequest, () => _document.AppendChild(_document.CreateElement("p")));
        CheckError(DomErrorKind.HierarchyRequest, () => _document.AppendChild(doctype));
        _document.InsertBefore(doctype, root);
        CheckError(DomErrorKind.HierarchyRequest, () => _document.InsertBefore(_document.CreateDocumentType("html", "", ""), root));
        CheckError(DomErrorKind.HierarchyRequest, () => _document.InsertBefore(root, doctype));

        // The replaced nodes do not count.
        var newRoot = _document.CreateElement("body");
        _document.ReplaceChild(newRoot, root);
        _document.ReplaceChild(_document.CreateDocumentType("xml", "", ""), doctype);
        newRoot.ReplaceWith(_document.CreateComment("c"), root);
        Assert.Same(root, _document.DocumentElement);
        Assert.Equal("xml", _document.DocumentType!.Name);
    }

    [Fact]
    public void AnAttributeIsNeverAChild()
    {
        var root = _document.CreateElement("p");
        CheckError(DomErrorKind.HierarchyRequest, () => root.AppendChild(_document.CreateAttribute("a")));
    }

    [Fact]
    public void AMovedNodeKeepsItsTree()
    {
        var sample = new TreeSample("div(p(b) i)");
        var root = (Element)sample.Root;
        var paragraph = sample.Find(HtmlTag.P);
        root.MoveBefore(sample.Find(HtmlTag.B), paragraph);
        root.MoveBefore(paragraph, null);
        root.MoveBefore(paragraph, paragraph);
        Assert.Equal("div(b i p)", TreeSample.Describe(root));
        CheckError(DomErrorKind.HierarchyRequest, () => root.MoveBefore(sample.Document.CreateText("x"), null));
        CheckError(DomErrorKind.HierarchyRequest, () => paragraph.MoveBefore(root, null));
        CheckError(DomErrorKind.HierarchyRequest, () => root.MoveBefore(sample.Document.CreateFragment(), null));
    }

    [Fact]
    public void TextIsInsertedAtTheEdges()
    {
        var sample = new TreeSample("div(p('x'))");
        var paragraph = sample.Find(HtmlTag.P);
        Assert.True(paragraph.InsertAdjacent(AdjacentPosition.BeforeBegin, "1"));
        Assert.True(paragraph.InsertAdjacent(AdjacentPosition.AfterBegin, "2"));
        Assert.True(paragraph.InsertAdjacent(AdjacentPosition.BeforeEnd, "3"));
        Assert.True(paragraph.InsertAdjacent(AdjacentPosition.AfterEnd, sample.Document.CreateElement("i")));
        Assert.Equal("div('1' p('2' 'x' '3') i)", TreeSample.Describe(sample.Root));
        Assert.False(((Element)sample.Root).InsertAdjacent(AdjacentPosition.AfterEnd, "4"));
        Assert.Throws<ArgumentOutOfRangeException>(() => paragraph.InsertAdjacent((AdjacentPosition)9, "5"));
    }

    [Fact]
    public void TheTextOfANodeReplacesItsChildren()
    {
        var sample = new TreeSample("div('a' p('b' !no!) 'c')");
        Assert.Equal("abc", sample.Root.TextContent);
        sample.Root.TextContent = "new";
        Assert.Equal("div('new')", TreeSample.Describe(sample.Root));
        sample.Root.TextContent = "";
        Assert.False(sample.Root.HasChildren);
        Assert.Null(_document.TextContent);
        _document.TextContent = "ignored";
        Assert.False(_document.HasChildren);
    }

    private static void CheckError(DomErrorKind expected, Action action)
    {
        Assert.Equal(expected, Assert.Throws<DomException>(action).Kind);
    }
}
