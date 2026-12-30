using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Dom;

namespace HyperText.Editing.History;

// Collects all changes of a document while a command runs.
internal sealed class ChangeRecorder : DocumentObserver
{
    private List<EditChange>? _changes;

    // Whether the changes come from the history itself, which knows them already.
    public bool IsPaused { get; set; }

    // Something other than a command changed the document, so older steps do not fit anymore.
    public event Action? ForeignChange;

    public void Start(List<EditChange> changes)
    {
        _changes = changes;
    }

    public void Stop()
    {
        _changes = null;
    }

    protected internal override void NotifyNodesInserted(ContainerNode parent, Node first, Node last)
    {
        if (IsPaused)
        {
            return;
        }

        var nodes = ImmutableArray.CreateBuilder<Node>();
        var node = first;
        while (node != last)
        {
            nodes.Add(node);
            node = node.NextSibling!;
        }

        nodes.Add(last);
        Add(parent, new ChildrenChange(parent, nodes.DrainToImmutable(), last.NextSibling, true));
    }

    protected internal override void NotifyNodesRemoved(ContainerNode parent, ReadOnlySpan<Node> nodes, Node? previous, Node? next)
    {
        if (!IsPaused)
        {
            Add(parent, new ChildrenChange(parent, [.. nodes], next, false));
        }
    }

    protected internal override void NotifyAttributesChanged(Element element, AttributeSet previous)
    {
        if (!IsPaused)
        {
            Add(element, new AttributeChange(element, previous, element.Attributes));
        }
    }

    protected internal override void NotifyTextChanged(CharacterData node, int offset, string removedText, int insertedLength)
    {
        if (!IsPaused)
        {
            Add(node, new TextChange(node, offset, removedText, node.GetText(offset, insertedLength)));
        }
    }

    private void Add(Node node, EditChange change)
    {
        if (_changes is not null)
        {
            _changes.Add(change);
        }
        else if (node.GetRoot() is Document)
        {
            ForeignChange?.Invoke();
        }
    }
}
