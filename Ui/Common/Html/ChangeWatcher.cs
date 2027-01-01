using System;
using HyperText.Dom;

namespace HyperText.Ui.Common.Html;

// Reports every change of a document together with the node where it happened, or null if the focus
// has moved.
internal sealed class ChangeWatcher : DocumentObserver
{
    private readonly Action<Node?> _report;

    public ChangeWatcher(Action<Node?> report)
    {
        _report = report;
    }

    protected internal override void NotifyNodesInserted(ContainerNode parent, Node first, Node last)
    {
        _report(parent);
    }

    protected internal override void NotifyNodesRemoved(ContainerNode parent, ReadOnlySpan<Node> nodes, Node? previous, Node? next)
    {
        _report(parent);
    }

    protected internal override void NotifyAttributesChanged(Element element, AttributeSet previous)
    {
        _report(element);
    }

    protected internal override void NotifyTextChanged(CharacterData node, int offset, string removedText, int insertedLength)
    {
        _report(node);
    }

    protected internal override void NotifyStateChanged(Element element)
    {
        _report(element);
    }

    protected internal override void NotifyFocusChanged(Element? previous, Element? current)
    {
        _report(null);
    }

    protected internal override void NotifyShadowRootAttached(Element host)
    {
        _report(host);
    }
}
