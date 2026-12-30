using System;
using System.Collections.Generic;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class NodeTraversalTests
{
    private readonly TreeSample _sample = new("div(p('a' b('c')) 'd' i(u !e!) s)");

    private Document Document => _sample.Document;

    [Fact]
    public void AnIteratorGoesInBothDirections()
    {
        var iterator = Document.CreateNodeIterator(_sample.Root);
        Assert.Same(_sample.Root, iterator.ReferenceNode);
        Assert.True(iterator.IsBeforeReferenceNode);
        Assert.Equal(["DIV", "P", "#text", "B", "#text", "#text", "I", "U", "#comment", "S"], ReadNames(iterator.MoveNext));
        Assert.False(iterator.IsBeforeReferenceNode);
        Assert.Equal(["S", "#comment", "U", "I", "#text", "#text", "B", "#text", "P", "DIV"], ReadNames(iterator.MovePrevious));
        Assert.True(iterator.IsBeforeReferenceNode);
    }

    [Fact]
    public void OnlySomeNodesAreShown()
    {
        var iterator = Document.CreateNodeIterator(_sample.Root, NodeKinds.Text | NodeKinds.Comment);
        Assert.Equal(["#text", "#text", "#text", "#comment"], ReadNames(iterator.MoveNext));

        // An iterator treats a rejected node like a skipped one.
        iterator = Document.CreateNodeIterator(_sample.Root, NodeKinds.Element, node => node.NodeName is "P" or "I"
            ? NodeFilterResult.Reject
            : NodeFilterResult.Accept);
        Assert.Equal(["DIV", "B", "U", "S"], ReadNames(iterator.MoveNext));
    }

    [Fact]
    public void AnIteratorContinuesAfterARemoval()
    {
        var iterator = Document.CreateNodeIterator(_sample.Root, NodeKinds.Element);
        for (var i = 0; i < 3; i++)
        {
            iterator.MoveNext();
        }

        Assert.Equal("B", iterator.ReferenceNode.NodeName);
        _sample.Find(HtmlTag.P).Remove();
        Assert.Same(_sample.Root, iterator.ReferenceNode);
        Assert.Equal("I", iterator.MoveNext()!.NodeName);

        // In front of the last nodes, the next remaining node replaces them.
        iterator.MovePrevious();
        Assert.True(iterator.IsBeforeReferenceNode);
        iterator.ReferenceNode.Remove();
        Assert.Equal("S", iterator.ReferenceNode.NodeName);
        iterator.ReferenceNode.Remove();
        Assert.Equal("#text", iterator.ReferenceNode.NodeName);
        Assert.False(iterator.IsBeforeReferenceNode);
        Assert.Null(iterator.MoveNext());
    }

    [Fact]
    public void AnIteratorFollowsItsRootToAnotherDocument()
    {
        var iterator = Document.CreateNodeIterator(_sample.Root, NodeKinds.Element);
        iterator.MoveNext();
        iterator.MoveNext();
        var target = new Document();
        target.AdoptNode(_sample.Root);
        _sample.Find(HtmlTag.P).Remove();
        Assert.Same(_sample.Root, iterator.ReferenceNode);
    }

    [Fact]
    public void AFilterCannotUseItsOwnIterator()
    {
        NodeIterator? iterator = null;
        iterator = Document.CreateNodeIterator(_sample.Root, NodeKinds.All, _ =>
        {
            iterator!.MoveNext();
            return NodeFilterResult.Accept;
        });
        Assert.Equal(DomErrorKind.InvalidState, Assert.Throws<DomException>(() => iterator.MoveNext()).Kind);

        // After an error of the filter, the iterator still works.
        var isFirst = true;
        iterator = Document.CreateNodeIterator(_sample.Root, NodeKinds.All, _ =>
        {
            if (isFirst)
            {
                isFirst = false;
                throw new InvalidOperationException();
            }

            return NodeFilterResult.Accept;
        });
        Assert.Throws<InvalidOperationException>(() => iterator.MoveNext());
        Assert.Same(_sample.Root, iterator.MoveNext());
    }

    [Fact]
    public void AWalkerMovesInAllDirections()
    {
        var walker = Document.CreateTreeWalker(_sample.Root, NodeKinds.Element);
        Assert.Equal("P", walker.MoveToFirstChild()!.NodeName);
        Assert.Equal("I", walker.MoveToNextSibling()!.NodeName);
        Assert.Equal("S", walker.MoveToNextSibling()!.NodeName);
        Assert.Null(walker.MoveToNextSibling());
        Assert.Equal("S", walker.Current.NodeName);
        Assert.Equal("I", walker.MoveToPreviousSibling()!.NodeName);
        Assert.Equal("U", walker.MoveToLastChild()!.NodeName);
        Assert.Equal("I", walker.MoveToParent()!.NodeName);
        Assert.Equal("B", walker.MovePrevious()!.NodeName);
        Assert.Equal("I", walker.MoveNext()!.NodeName);
        walker.Current = walker.Root;
        Assert.Null(walker.MoveToParent());
        Assert.Null(walker.MovePrevious());
        Assert.Null(walker.MoveToNextSibling());
        Assert.Equal(["P", "B", "I", "U", "S"], ReadNames(walker.MoveNext));
    }

    [Fact]
    public void AWalkerLeavesOutNodes()
    {
        // The children of a skipped node replace it. A rejected node is gone with everything in it.
        var walker = Document.CreateTreeWalker(_sample.Root, NodeKinds.Element, node => node.NodeName switch
        {
            "P" => NodeFilterResult.Skip,
            "I" => NodeFilterResult.Reject,
            _ => NodeFilterResult.Accept,
        });
        Assert.Equal("B", walker.MoveToFirstChild()!.NodeName);
        Assert.Equal("S", walker.MoveToNextSibling()!.NodeName);
        Assert.Equal("B", walker.MoveToPreviousSibling()!.NodeName);
        Assert.Equal("DIV", walker.MoveToParent()!.NodeName);
        Assert.Equal(["B", "S"], ReadNames(walker.MoveNext));
        Assert.Equal(["B", "DIV"], ReadNames(walker.MovePrevious));
    }

    private static List<string> ReadNames(Func<Node?> move)
    {
        var names = new List<string>();
        while (move() is { } node)
        {
            names.Add(node.NodeName);
        }

        return names;
    }
}
