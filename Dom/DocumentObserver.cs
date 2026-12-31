using System;

namespace HyperText.Dom;

/// <summary>
/// Learns about every change of the nodes of a document, also about those outside of its tree. Each
/// notice contains enough to reverse the change.
/// </summary>
/// <remarks>
/// The methods are called directly after each change. They must not change any node themselves.
/// </remarks>
public abstract class DocumentObserver
{
    /// <summary>Is called after nodes got a parent.</summary>
    /// <param name="parent">The parent.</param>
    /// <param name="first">The first of the new nodes.</param>
    /// <param name="last">The last of the new nodes, which can be the first one too.</param>
    protected internal virtual void NotifyNodesInserted(ContainerNode parent, Node first, Node last)
    {
    }

    /// <summary>Is called after nodes were removed from their parent.</summary>
    /// <param name="parent">The former parent.</param>
    /// <param name="nodes">The nodes in their former order.</param>
    /// <param name="previous">The sibling before the first removed node, or null.</param>
    /// <param name="next">The sibling after the last removed node, or null.</param>
    protected internal virtual void NotifyNodesRemoved(ContainerNode parent, ReadOnlySpan<Node> nodes, Node? previous, Node? next)
    {
    }

    /// <summary>Is called after an element got other attributes.</summary>
    /// <param name="element">The element with its new attributes.</param>
    /// <param name="previous">The attributes before the change.</param>
    protected internal virtual void NotifyAttributesChanged(Element element, AttributeSet previous)
    {
    }

    /// <summary>Is called after the text of a node changed.</summary>
    /// <param name="node">The node with its new text.</param>
    /// <param name="offset">Where the change starts.</param>
    /// <param name="removedText">The text that was there before.</param>
    /// <param name="insertedLength">The length of the new text at this place.</param>
    protected internal virtual void NotifyTextChanged(CharacterData node, int offset, string removedText, int insertedLength)
    {
    }

    /// <summary>
    /// Is called after something changed that is not an attribute, such as the value of a form
    /// field, the option that is chosen in a list, or whether a dialog box is modal.
    /// </summary>
    /// <param name="element">The element with its new state.</param>
    protected internal virtual void NotifyStateChanged(Element element)
    {
    }

    /// <summary>
    /// Is called after the focus moved. This is not a change of the document itself.
    /// </summary>
    /// <param name="previous">The element that had the focus, or null.</param>
    /// <param name="current">The element that has the focus now, or null.</param>
    protected internal virtual void NotifyFocusChanged(Element? previous, Element? current)
    {
    }

    /// <summary>
    /// Is called after code created a shadow root for an element. This change cannot be reversed.
    /// </summary>
    /// <param name="host">The element with its shadow root.</param>
    protected internal virtual void NotifyShadowRootAttached(Element host)
    {
    }
}
