using System;
using System.Collections.Immutable;
using HyperText.Dom.Events;
using HyperText.Dom.Focus;

namespace HyperText.Dom;

// Which element gets the keys that the user presses.
public sealed partial class Document
{
    private bool _hasFocus = true;

    /// <summary>
    /// The element that has the focus. If there is none, this is the body or, if that is missing,
    /// the outermost element. For an element inside of a shadow tree, this is the host of the tree.
    /// </summary>
    public Element? FocusedElement
    {
        get
        {
            Node? node = FocusTarget;
            while (node?.GetRoot() is ShadowRoot shadowRoot)
            {
                node = shadowRoot.Host;
            }

            return node as Element ?? Body ?? DocumentElement;
        }
    }

    /// <summary>
    /// Whether the window with the document has the focus. The control sets this. The events
    /// <c>blur</c> and <c>focus</c> report it to the focused element.
    /// </summary>
    public bool HasFocus
    {
        get => _hasFocus;
        set
        {
            if (_hasFocus == value)
            {
                return;
            }

            _hasFocus = value;
            if (FocusTarget is { } target)
            {
                NotifyFocusChanged(target, target);
                SendFocusEvents(target, null, value);
            }
        }
    }

    // The element itself, even inside of a shadow tree. Null if nothing has the focus.
    internal Element? FocusTarget { get; private set; }

    // What the last call of the method "Focus" said about it.
    internal bool? IsFocusVisible { get; private set; }

    // The user works with the keyboard now, so the ring around the element with the focus becomes
    // visible, even if it was a click that moved the focus there.
    internal void ShowFocus()
    {
        if (IsFocusVisible is false)
        {
            IsFocusVisible = true;
            NotifyFocusChanged(FocusTarget, FocusTarget);
        }
    }

    // The new element is focusable, or a dialog box that lacks anything better.
    internal void MoveFocus(Element? target, FocusOptions? options)
    {
        var previous = FocusTarget;
        IsFocusVisible = options?.IsFocusVisible;
        if (previous != target)
        {
            FocusTarget = null;
            if (previous is not null)
            {
                SendFocusEvents(previous, target, false);
            }

            // A listener can have moved the focus somewhere else, or removed the new element.
            if (FocusTarget is not null || target is { IsConnected: false })
            {
                return;
            }

            FocusTarget = target;
            NotifyFocusChanged(previous, target);
            if (target is not null)
            {
                SendFocusEvents(target, previous, true);
            }
        }

        if (target is not null && FocusTarget == target && options is not { PreventsScrolling: true })
        {
            Host?.RevealElement(target);
        }
    }

    // The focused element left the tree. No event reports that.
    private void ForgetRemovedFocus(ReadOnlySpan<Node> removedNodes)
    {
        if (FocusTarget is not { } target)
        {
            return;
        }

        foreach (var node in removedNodes)
        {
            if (node.ContainsWithShadows(target))
            {
                FocusTarget = null;
                NotifyFocusChanged(target, null);
                return;
            }
        }
    }

    private void SendFocusEvents(Element target, Element? other, bool isFocused)
    {
        ImmutableArray<string> types = isFocused
            ? ["focus", "focusin"]
            : ["blur", "focusout"];
        for (var i = 0; i < types.Length; i++)
        {
            // Only the second event of each pair visits the ancestors.
            var options = new FocusEventOptions
            {
                Bubbles = i > 0,
                IsComposed = true,
                RelatedTarget = other,
            };
            target.DispatchTrustedEvent(new FocusEvent(types[i], options));
        }
    }

    private void NotifyFocusChanged(Element? previous, Element? current)
    {
        // The state of an element that a style sheet can use changed.
        ChangeCount++;
        foreach (var observer in _observers)
        {
            observer.NotifyFocusChanged(previous, current);
        }
    }
}
