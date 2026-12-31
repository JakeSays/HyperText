using System;
using System.Collections.Generic;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class SlotTests
{
    private readonly Document _document = new();
    private readonly Element _host;
    private readonly List<string> _changes = [];

    public SlotTests()
    {
        _host = _document.CreateElement("div");
        _document.AppendChild(_host);
    }

    [Fact]
    public void ChildrenGoToTheFirstSlotWithTheirName()
    {
        var root = Attach();
        var first = AddChild("a");
        var text = _host.AppendChild(_document.CreateText("x"));
        _host.AppendChild(_document.CreateComment("y"));
        var second = AddChild("a");
        var other = AddChild("b");
        var named = AddSlot(root, "a", "1");
        var duplicate = AddSlot(root, "a", "2");
        var unnamed = AddSlot(root, "", "3");
        Assert.Equal<Node>([first, second], named.AssignedNodes);
        Assert.Empty(duplicate.AssignedNodes);
        Assert.Equal<Node>([text], unnamed.AssignedNodes);
        Assert.Empty(unnamed.AssignedElements);
        Assert.Same(named, first.AssignedSlot);
        Assert.Same(unnamed, text.AssignedSlot);
        Assert.Null(other.AssignedSlot);
        Assert.Null(named.AssignedSlot);

        named.Remove();
        Assert.Empty(named.AssignedNodes);
        Assert.Equal<Node>([first, second], duplicate.AssignedNodes);
        duplicate.NameAttribute = "b";
        Assert.Equal<Node>([other], duplicate.AssignedNodes);
        first.SlotName = "b";
        Assert.Equal<Node>([first, other], duplicate.AssignedNodes);
    }

    [Fact]
    public void ASlotReportsItsChangesOnce()
    {
        var root = Attach();
        var slot = AddSlot(root, "", "1");
        Run();
        Assert.Empty(_changes);

        var child = AddChild("");
        AddChild("");
        Assert.Empty(_changes);
        Run();
        CheckChanges("1");

        child.SlotName = "x";
        Run();
        CheckChanges("1");
        child.Remove();
        Run();
        CheckChanges();

        slot.Remove();
        Run();
        CheckChanges("1");
    }

    [Fact]
    public void ANewFirstSlotTakesTheNodes()
    {
        var root = Attach();
        AddChild("");
        AddSlot(root, "", "2");
        Run();
        CheckChanges("2");

        root.Prepend(CreateSlot("", "1"));
        Run();
        CheckChanges("1", "2");
        AddSlot(root, "", "3");
        Run();
        CheckChanges();

        // The slots leave one after another, so the last one also gets the node for a moment.
        root.ReplaceChildren();
        Run();
        CheckChanges("2", "1", "3");
    }

    [Fact]
    public void ARenamedSlotGivesItsNodesAway()
    {
        var root = Attach();
        AddChild("a");
        AddChild("b");
        var first = AddSlot(root, "a", "1");
        AddSlot(root, "a", "2");
        AddSlot(root, "b", "3");
        Run();
        _changes.Clear();
        first.NameAttribute = "b";
        Run();
        CheckChanges("1", "2", "3");
        first.NameAttribute = "c";
        Run();
        CheckChanges("1", "3");
    }

    [Fact]
    public void AnEmptySlotReportsChangesOfItsOwnContent()
    {
        var root = Attach();
        var slot = AddSlot(root, "", "1");
        var fallback = slot.AppendChild(_document.CreateElement("i"));
        Run();
        CheckChanges("1");
        AddChild("");
        Run();
        CheckChanges("1");
        fallback.Remove();
        Run();
        CheckChanges();
    }

    [Fact]
    public void SeveralSlotsReportInTheirOrder()
    {
        var root = Attach();
        AddChild("a");
        AddChild("b");
        AddChild("c");
        var box = _document.CreateElement("p");
        box.Append(CreateSlot("c", "1"), CreateSlot("b", "2"), CreateSlot("a", "3"));
        root.Append(CreateSlot("b", "0"), box, CreateSlot("a", "4"));
        Run();
        _changes.Clear();
        box.Remove();
        Run();
        CheckChanges("4", "1", "3");
        root.Prepend(box);
        Run();
        CheckChanges("1", "2", "3", "0", "4");
    }

    [Fact]
    public void CodeCanAssignNodes()
    {
        var root = Attach(SlotAssignmentMode.Manual);
        var first = AddChild("");
        var second = AddChild("");
        var slot = AddSlot(root, "", "1");
        var other = AddSlot(root, "", "2");
        Run();
        CheckChanges();
        Assert.Null(first.AssignedSlot);

        slot.Assign(second, first, second);
        Assert.Equal<Node>([second, first], slot.AssignedNodes);
        Run();
        CheckChanges("1");
        slot.Assign(second, first);
        Run();
        CheckChanges();
        other.Assign(first);
        Assert.Equal<Node>([second], slot.AssignedNodes);
        Assert.Same(other, first.AssignedSlot);
        Run();
        CheckChanges("1", "2");

        // The choice counts again after the node has returned.
        first.Remove();
        Assert.Null(first.AssignedSlot);
        Assert.Empty(other.AssignedNodes);
        Run();
        CheckChanges("2");
        _host.AppendChild(first);
        Assert.Same(other, first.AssignedSlot);
        other.Remove();
        Assert.Null(first.AssignedSlot);
        root.AppendChild(other);
        Assert.Same(other, first.AssignedSlot);

        slot.Assign();
        Assert.Empty(slot.AssignedNodes);
        Assert.Throws<ArgumentException>(() => slot.Assign(_document.CreateComment("")));
    }

    [Fact]
    public void ManualChangesReportInTheOrderOfTheTree()
    {
        var root = Attach(SlotAssignmentMode.Manual);
        var first = AddChild("");
        var second = AddChild("");
        var slots = new[] { AddSlot(root, "", "1"), AddSlot(root, "", "2"), AddSlot(root, "", "3") };
        slots[0].Assign(first);
        slots[1].Assign(second);
        Run();
        _changes.Clear();
        slots[2].Assign(second, first);
        Run();
        CheckChanges("1", "2", "3");
    }

    [Fact]
    public void NestedSlotsAreFlattened()
    {
        // The slot of the outer tree is a child of an inner host, and its nodes appear in the slot
        // of that one.
        var root = Attach();
        var text = _host.AppendChild(_document.CreateText("x"));
        var innerHost = root.AppendChild(_document.CreateElement("div"));
        var outerSlot = CreateSlot("", "1");
        innerHost.Append(outerSlot, _document.CreateElement("b"));
        var innerSlot = AddSlot(innerHost.AttachShadow(new ShadowRootOptions(ShadowRootMode.Open)), "", "2");
        Assert.Equal<Node>([outerSlot, innerHost.LastChild!], innerSlot.AssignedNodes);
        Assert.Equal<Node>([text, innerHost.LastChild!], innerSlot.GetFlattenedNodes());
        Assert.Equal([innerHost.LastElementChild!], innerSlot.GetFlattenedElements());

        text.Remove();
        var fallback = outerSlot.AppendChild(_document.CreateElement("i"));
        Assert.Equal<Node>([fallback, innerHost.LastChild!], innerSlot.GetFlattenedNodes());

        var detached = CreateSlot("", "3");
        detached.AppendChild(_document.CreateElement("i"));
        Assert.Empty(detached.GetFlattenedNodes());
    }

    [Fact]
    public void TheComposedTreeIsWhatIsDisplayed()
    {
        var child = AddChild("");
        var hidden = AddChild("x");
        var root = Attach();
        var slot = AddSlot(root, "", "1");
        var fallback = slot.AppendChild(_document.CreateElement("i"));
        Assert.Equal<Node>([slot], ListComposed(_host));
        Assert.Equal<Node>([child], ListComposed(slot));
        Assert.Empty(ListComposed(child));
        Assert.Same(slot, child.GetComposedParent());
        Assert.Same(_host, slot.GetComposedParent());
        Assert.Null(hidden.GetComposedParent());
        Assert.Null(fallback.GetComposedParent());
        Assert.Null(root.GetComposedParent());
        Assert.Same(_document, _host.GetComposedParent());

        child.Remove();
        Assert.Equal<Node>([fallback], ListComposed(slot));
        Assert.Same(slot, fallback.GetComposedParent());
    }

    [Fact]
    public void OnlySomeElementsCanHaveAShadowRoot()
    {
        var root = Attach();
        Assert.Same(_host, root.Host);
        CheckNotSupported(() => _host.AttachShadow(new ShadowRootOptions(ShadowRootMode.Open)));
        CheckNotSupported(() => _document.CreateElement("a").AttachShadow(new ShadowRootOptions(ShadowRootMode.Open)));
        CheckNotSupported(() => _document.CreateElementWithNamespace("urn:x", "div").AttachShadow(new ShadowRootOptions(ShadowRootMode.Open)));

        // Code can claim a shadow root of the markup, but only with the same mode.
        var host = _document.CreateElement("p");
        var declared = host.AttachShadowUnchecked(new ShadowRootOptions(ShadowRootMode.Open), true);
        declared.Append("x");
        CheckNotSupported(() => host.AttachShadow(new ShadowRootOptions(ShadowRootMode.Closed)));
        Assert.Same(declared, host.AttachShadow(new ShadowRootOptions(ShadowRootMode.Open)));
        Assert.False(declared.HasChildren);
        CheckNotSupported(() => host.AttachShadow(new ShadowRootOptions(ShadowRootMode.Open)));
    }

    [Fact]
    public void ManyChildrenAreNotAProblem()
    {
        const int Count = 100_000;
        var root = Attach();
        var slot = AddSlot(root, "", "1");
        for (var i = 0; i < Count; i++)
        {
            AddChild("");
        }

        Assert.Equal(Count, slot.AssignedNodes.Length);
        _host.ReplaceChildren();
        Assert.Empty(slot.AssignedNodes);
        for (var i = 0; i < Count; i++)
        {
            slot.AppendChild(_document.CreateElement("slot"));
        }

        AddChild("");
        root.ReplaceChildren();
        Assert.Empty(slot.AssignedNodes);
    }

    private static List<Node> ListComposed(Node node)
    {
        var nodes = new List<Node>();
        foreach (var child in node.ComposedChildren)
        {
            nodes.Add(child);
        }

        return nodes;
    }

    private static void CheckNotSupported(Action action)
    {
        Assert.Equal(DomErrorKind.NotSupported, Assert.Throws<DomException>(action).Kind);
    }

    private ShadowRoot Attach(SlotAssignmentMode mode = SlotAssignmentMode.ByName)
    {
        return _host.AttachShadow(new ShadowRootOptions(ShadowRootMode.Open, mode));
    }

    private Element AddChild(string slotName)
    {
        var child = _document.CreateElement("b");
        if (slotName is not "")
        {
            child.SlotName = slotName;
        }

        return _host.AppendChild(child);
    }

    private SlotElement CreateSlot(string name, string label)
    {
        var slot = (SlotElement)_document.CreateElement("slot");
        slot.NameAttribute = name;
        slot.AddEventListener("slotchange", current =>
        {
            Assert.True(current.IsTrusted);
            if (current.Target == slot)
            {
                _changes.Add(label);
            }
        });
        return slot;
    }

    private SlotElement AddSlot(ContainerNode parent, string name, string label)
    {
        return parent.AppendChild(CreateSlot(name, label));
    }

    private void Run()
    {
        _document.Microtasks.Run();
    }

    private void CheckChanges(params string[] labels)
    {
        Assert.Equal(labels, _changes);
        _changes.Clear();
    }
}
