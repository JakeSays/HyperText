using System;
using Xunit;

namespace HyperText.Dom.Tests;

// Every operation on a subtree has to be a loop, and its time has to grow with the number of nodes
// only. A recursive operation would end the whole process here, and a slow one would last for
// hours.
public sealed class LargeTreeTests
{
    private const int NodeCount = 500_000;

    private readonly Document _document = new();

    [Fact]
    public void ADeepTreeIsCopiedComparedAndMoved()
    {
        var root = CreateDeepTree(out var deepest);
        var copy = root.Clone(true);
        Assert.True(root.IsEqualTo(copy));
        Assert.Equal("ab", copy.TextContent);
        Assert.True(root.Contains(deepest));
        Assert.Equal(TreePositions.ContainedBy | TreePositions.Following, root.ComparePosition(deepest));

        var target = new Document();
        target.AdoptNode(root);
        Assert.Same(target, deepest.Document);
        root.Normalize();
        Assert.Equal(1, deepest.GetLength());
        Assert.True(target.ImportNode(copy, true).HasChildren);
    }

    [Fact]
    public void ADeepTreeIsObservedAndRemoved()
    {
        var root = CreateDeepTree(out var deepest);
        var outer = _document.CreateElement("div");
        outer.AppendChild(root);
        var observer = new MutationObserver((_, _) =>
        {
        });
        observer.Observe(outer, new MutationObserverOptions(observesChildren: true, observesText: true, observesSubtree: true));
        ((Text)deepest.FirstChild!).Data = "x";
        root.Remove();
        Assert.Equal(2, observer.TakeRecords().Length);
        outer.InsertBefore(root, null);
        Assert.Equal("xb", outer.TextContent);
    }

    [Fact]
    public void ARangeCrossesDeepTrees()
    {
        var outer = _document.CreateElement("div");
        outer.Append(CreateDeepTree(out var first), CreateDeepTree(out var last));
        using var range = _document.CreateRange();
        range.SetStart(first.FirstChild!, 0);
        range.SetEnd(last.FirstChild!, 1);
        Assert.Equal("aba", range.ToString());
        Assert.Same(outer, range.CommonAncestor);
        Assert.Equal("aba", range.CloneContents().TextContent);
        Assert.Equal("aba", range.ExtractContents().TextContent);
        Assert.Equal("b", outer.TextContent);
        Assert.Same(outer, range.Start.Node);
    }

    [Fact]
    public void AWideTreeChangesInLinearTime()
    {
        var root = _document.CreateElement("div");
        for (var i = 0; i < NodeCount; i++)
        {
            root.AppendChild(_document.CreateText("a"));
        }

        using var range = _document.CreateRange();
        range.SelectContents(root);
        Assert.Equal(NodeCount, range.End.Offset);
        root.Normalize();
        Assert.Equal(1, root.GetLength());
        Assert.Equal(NodeCount, root.TextContent!.Length);

        var items = new NodeOrText[NodeCount];
        Array.Fill(items, "b");
        root.Append(items);
        Assert.Equal(NodeCount + 1, root.GetLength());
        root.ReplaceChildren();
        Assert.True(range.IsCollapsed);
    }

    private Element CreateDeepTree(out Element deepest)
    {
        var root = _document.CreateElement("div");
        deepest = root;
        for (var i = 1; i < NodeCount; i++)
        {
            deepest = deepest.AppendChild(_document.CreateElement(HtmlTag.B));
        }

        deepest.Append("a", "b");
        return root;
    }
}
