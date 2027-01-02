using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class NodeTests
{
    private const int ElementSize = 112;
    private const int TextSize = 80;

    private readonly Document _document = new();

    [Fact]
    public void ANewNodeBelongsToItsDocumentAndHasNoLinks()
    {
        var element = _document.CreateElement(HtmlTag.Div);
        Assert.Same(_document, element.Document);
        Assert.Same(_document, _document.Document);
        Assert.Null(element.Parent);
        Assert.Null(element.PreviousSibling);
        Assert.Null(element.NextSibling);
        Assert.Null(element.FirstChild);
        Assert.Null(element.LastChild);
        Assert.Null(element.RenderingData);
        Assert.Same(AttributeSet.Empty, element.Attributes);
    }

    [Fact]
    public void EveryNodeReportsItsKind()
    {
        Assert.Equal(NodeKind.Document, _document.Kind);
        Assert.Equal(NodeKind.DocumentFragment, _document.CreateFragment().Kind);
        Assert.Equal(NodeKind.DocumentType, _document.CreateDocumentType("html", "", "").Kind);
        Assert.Equal(NodeKind.Element, _document.CreateElement(HtmlTag.P).Kind);
        Assert.Equal(NodeKind.Text, _document.CreateText("a").Kind);
        Assert.Equal(NodeKind.Comment, _document.CreateComment("a").Kind);
        Assert.Equal(NodeKind.ProcessingInstruction, _document.CreateProcessingInstruction("a", "b").Kind);
    }

    [Fact]
    public void CopiesStartWithoutUserData()
    {
        var element = _document.CreateElement(HtmlTag.Div);
        var text = _document.CreateText("a");
        element.AppendChildUnchecked(text);
        element.UserData = "source";
        text.UserData = element;
        var copy = (Element)element.Clone(true);
        Assert.Equal("source", element.UserData);
        Assert.Same(element, text.UserData);
        Assert.Null(copy.UserData);
        Assert.Null(copy.FirstChild!.UserData);
    }

    [Fact]
    public void ChildrenAreInsertedAtTheRightPlace()
    {
        var parent = _document.CreateElement(HtmlTag.Div);
        var first = _document.CreateText("1");
        var second = _document.CreateText("2");
        var third = _document.CreateText("3");
        parent.AppendChildUnchecked(second);
        parent.InsertBeforeUnchecked(first, second);
        parent.InsertBeforeUnchecked(third, null);
        CheckChildren(parent, [first, second, third]);

        parent.RemoveChildUnchecked(second);
        CheckChildren(parent, [first, third]);
        Assert.Null(second.Parent);
        Assert.Null(second.PreviousSibling);
        Assert.Null(second.NextSibling);

        parent.InsertBeforeUnchecked(second, first);
        CheckChildren(parent, [second, first, third]);
        parent.RemoveChildUnchecked(second);
        parent.RemoveChildUnchecked(third);
        parent.RemoveChildUnchecked(first);
        CheckChildren(parent, []);
    }

    [Fact]
    public void ATemplateKeepsItsContentsOutsideTheTree()
    {
        var element = _document.CreateElement(HtmlTag.Template);
        var template = Assert.IsType<TemplateElement>(element);
        var content = _document.CreateElement(HtmlTag.P);
        template.Contents.AppendChildUnchecked(content);
        Assert.Null(template.FirstChild);
        Assert.Same(template, template.Contents.Host);
        Assert.Null(_document.CreateFragment().Host);

        var svgTemplate = _document.CreateElement(_document.GetElementName(MarkupNamespace.Svg, "template"));
        Assert.IsNotType<TemplateElement>(svgTemplate);
    }

    // The DOM design plans memory with these sizes.
    [Fact]
    public void NodesHaveTheirPlannedSize()
    {
        Assert.Equal(ElementSize, MeasureSize(() => _document.CreateElement(HtmlTag.Td)));
        Assert.Equal(TextSize, MeasureSize(() => _document.CreateText("a")));
    }

    private static void CheckChildren(ContainerNode parent, Node[] expected)
    {
        var children = new List<Node>();
        foreach (var child in parent.Children)
        {
            children.Add(child);
        }

        Assert.Equal(expected, children);
        Assert.Same(expected.FirstOrDefault(), parent.FirstChild);
        Assert.Same(expected.LastOrDefault(), parent.LastChild);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Same(parent, expected[i].Parent);
            Assert.Same(expected.ElementAtOrDefault(i - 1), expected[i].PreviousSibling);
            Assert.Same(expected.ElementAtOrDefault(i + 1), expected[i].NextSibling);
        }
    }

    private static long MeasureSize(Func<Node> create)
    {
        // The first call may allocate for other reasons, such as compiling the method.
        create();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var node = create();
        var size = GC.GetAllocatedBytesForCurrentThread() - before;
        GC.KeepAlive(node);
        return size;
    }
}
