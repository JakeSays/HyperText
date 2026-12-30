using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class TraversalTests
{
    private const int LargeCount = 500_000;
    private const int RandomSeedCount = 50;
    private const int ChangesPerSeed = 200;
    private const int MaximumNodeCount = 40;

    private readonly Document _document = new();

    [Fact]
    public void TraversalStaysInsideTheSubtree()
    {
        var root = _document.CreateElement(HtmlTag.Div);
        var before = Append(root, _document.CreateText("before"));
        var paragraph = _document.CreateElement(HtmlTag.P);
        Append(root, paragraph);
        var bold = _document.CreateElement(HtmlTag.B);
        Append(paragraph, bold);
        var inner = Append(bold, _document.CreateText("inner"));
        var last = Append(paragraph, _document.CreateText("last"));
        var after = Append(root, _document.CreateText("after"));

        Assert.Same(before, root.GetNext(root));
        Assert.Same(bold, paragraph.GetNext(paragraph));
        Assert.Same(last, inner.GetNext(paragraph));
        Assert.Null(last.GetNext(paragraph));
        Assert.Same(after, last.GetNext(root));
        Assert.Null(after.GetNext(root));

        Assert.Same(last, bold.GetNextSkippingChildren(paragraph));
        Assert.Same(after, paragraph.GetNextSkippingChildren(root));
        Assert.Null(paragraph.GetNextSkippingChildren(paragraph));

        Assert.Same(last, after.GetPrevious(root));
        Assert.Same(inner, last.GetPrevious(root));
        Assert.Same(paragraph, bold.GetPrevious(paragraph));
        Assert.Null(paragraph.GetPrevious(paragraph));
    }

    [Fact]
    public void AnEmptyContainerHasNoDescendants()
    {
        var element = _document.CreateElement(HtmlTag.Div);
        Assert.Empty(CollectForward(element));
        Assert.Null(element.GetNext(element));
        Assert.Null(element.GetPrevious(element));
        foreach (var child in element.Children)
        {
            Assert.Fail($"Unexpected child {child}");
        }
    }

    // Applies random changes to a tree and to a model made of plain lists, and compares the two.
    [Fact]
    public void RandomTreesMatchAModel()
    {
        for (var seed = 0; seed < RandomSeedCount; seed++)
        {
            var random = new Random(seed);
            var document = new Document();
            var root = document.CreateElement(HtmlTag.Div);
            var model = new Dictionary<Node, List<Node>>();
            model.Add(root, []);
            for (var change = 0; change < ChangesPerSeed; change++)
            {
                ChangeRandomly(document, random, model);
                var expected = new List<Node>();
                Flatten(root, model, expected);
                Assert.Equal(expected, CollectForward(root));
                expected.Reverse();
                Assert.Equal(expected, CollectBackward(root));
            }
        }
    }

    [Fact]
    public void AVeryDeepTreeIsTraversedInBothDirections()
    {
        var root = _document.CreateElement(HtmlTag.Div);
        ContainerNode parent = root;
        for (var i = 0; i < LargeCount; i++)
        {
            var child = _document.CreateElement(HtmlTag.Div);
            parent.AppendChildUnchecked(child);
            parent = child;
        }

        Assert.Equal(LargeCount, CountForward(root));
        Assert.Equal(LargeCount, CountBackward(root, parent));
    }

    [Fact]
    public void AVeryWideTreeIsTraversedInBothDirections()
    {
        var root = _document.CreateElement(HtmlTag.Div);
        for (var i = 0; i < LargeCount; i++)
        {
            var child = _document.CreateElement(HtmlTag.Br);
            root.AppendChildUnchecked(child);
        }

        Assert.Equal(LargeCount, CountForward(root));
        Assert.Equal(LargeCount, CountBackward(root, root.LastChild!));
    }

    [Fact]
    public void ForeachAllocatesNothing()
    {
        var root = _document.CreateElement(HtmlTag.Div);
        Append(root, _document.CreateText("a"));
        Append(root, _document.CreateText("b"));
        CountForward(root);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var count = CountForward(root);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(2, count);
        Assert.Equal(0, allocated);
    }

    private static Node Append(ContainerNode parent, Node child)
    {
        parent.AppendChildUnchecked(child);
        return child;
    }

    private static void ChangeRandomly(Document document, Random random, Dictionary<Node, List<Node>> model)
    {
        var parents = model.Keys.OfType<Element>().ToList();
        var parent = parents[random.Next(parents.Count)];
        var children = model[parent];
        var removes = children.Count > 0 && (model.Count > MaximumNodeCount || random.Next(3) is 0);
        if (removes)
        {
            var index = random.Next(children.Count);
            var removed = children[index];
            parent.RemoveChildUnchecked(removed);
            children.RemoveAt(index);
            RemoveFromModel(removed, model);
            return;
        }

        Node child = random.Next(3) is 0
            ? document.CreateText("a")
            : document.CreateElement(HtmlTag.Span);
        var position = random.Next(children.Count + 1);
        var reference = position == children.Count
            ? null
            : children[position];
        parent.InsertBeforeUnchecked(child, reference);
        children.Insert(position, child);
        model.Add(child, []);
    }

    private static void RemoveFromModel(Node node, Dictionary<Node, List<Node>> model)
    {
        foreach (var child in model[node])
        {
            RemoveFromModel(child, model);
        }

        model.Remove(node);
    }

    private static void Flatten(Node node, Dictionary<Node, List<Node>> model, List<Node> result)
    {
        foreach (var child in model[node])
        {
            result.Add(child);
            Flatten(child, model, result);
        }
    }

    private static List<Node> CollectForward(ContainerNode root)
    {
        var nodes = new List<Node>();
        foreach (var node in root.Descendants)
        {
            nodes.Add(node);
        }

        return nodes;
    }

    private static List<Node> CollectBackward(ContainerNode root)
    {
        Node last = root;
        while (last.LastChild is not null)
        {
            last = last.LastChild;
        }

        var nodes = new List<Node>();
        for (var node = last; node is not null && node != root; node = node.GetPrevious(root))
        {
            nodes.Add(node);
        }

        return nodes;
    }

    private static int CountForward(ContainerNode root)
    {
        var count = 0;
        foreach (var node in root.Descendants)
        {
            count++;
        }

        return count;
    }

    private static int CountBackward(ContainerNode root, Node last)
    {
        var count = 0;
        for (var node = last; node is not null && node != root; node = node.GetPrevious(root))
        {
            count++;
        }

        return count;
    }
}
