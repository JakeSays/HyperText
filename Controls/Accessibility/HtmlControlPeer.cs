using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Threading;
using HyperText.Controls.Html;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Layout.Scrolling;
using HyperText.Style;
using HyperText.Style.Selectors;

namespace HyperText.Controls.Accessibility;

// Supplies the document to a screen reader. Avalonia creates this object as soon as such a program
// requires the content of the window.
internal sealed class HtmlControlPeer : ControlAutomationPeer, IValueProvider
{
    // Avalonia keeps an element in memory as long as its owner exists, so each owner only gets a
    // limited number of them.
    private const int MaximumPeerCount = 256;

    private readonly HtmlControl _control;
    private readonly PeerLayer _layer;
    private PeerOwner? _owner;

    // The control that has the focus in place of a link, or null
    private PeerOwner? _focusOwner;

    // The content after the last update, or null until a program needs it
    private AccessibleTree? _tree;
    private List<ElementPeer>? _children;

    // The last text that a program has read
    private string? _value;
    private bool _isUpdatePending;

    public SpokenLabels Labels => _control.SpokenLabels;

    // Speaks the messages of an editor. The viewer does not have any.
    public AnnouncementPeer? Announcer { get; }

    bool IValueProvider.IsReadOnly => false;

    string? IValueProvider.Value => _value = FindValue();

    private AccessibleTree? Tree => _tree ??= _control.CreateAccessibleTree();

    // The layer is already a part of the control, because Avalonia reports each change of the inner
    // controls.
    public HtmlControlPeer(HtmlControl control, PeerLayer layer)
        : base(control)
    {
        _control = control;
        _layer = layer;
        Announcer = control.IsEditable
            ? new AnnouncementPeer(CreateOwner(), this)
            : null;
    }

    // The page has changed. Several changes in a row lead to a single update.
    public void ScheduleUpdate()
    {
        if (!_isUpdatePending)
        {
            _isUpdatePending = true;
            Dispatcher.UIThread.Post(Update, DispatcherPriority.Background);
        }
    }

    public void Speak(string text)
    {
        Announcer?.Speak(text);
    }

    public string FindName(AccessibleElement item)
    {
        var name = Tree is { } tree
            ? AccessibleNames.FindName(tree, item)
            : "";

        if (name.Length > 0)
        {
            return name;
        }

        if (item is { Role: ElementRole.Button, Part: { } part })
        {
            return Labels.GetScrollName(ScrollControl.FindSide(part));
        }

        // A user can at least guess the meaning of a link from its URI.
        return item is { Role: ElementRole.Link, Element: { } link }
            ? GetUri(link)
            : "";
    }

    public string? FindDescription(AccessibleElement item)
    {
        return Tree is { } tree
            ? AccessibleNames.FindDescription(tree, item)
            : null;
    }

    public string GetUri(Element link)
    {
        return HtmlControl.GetLinkUri(link);
    }

    public void Activate(StyleTarget target)
    {
        _control.ActivateTarget(target);
    }

    public void ShowElement(AccessibleElement item)
    {
        if (Tree?.FindArea(item) is { } area)
        {
            _control.ShowPageArea(FindSurroundingNode(item), area);
        }
    }

    // The box or text that an element moves with
    private static LayoutNode? FindSurroundingNode(AccessibleElement item)
    {
        if (item.Box is not null)
        {
            return ScrollContainers.FindContainingNode(item.Box);
        }

        return item.Pieces is [var piece, ..]
            ? piece.Node
            : null;
    }

    public Rect FindWindowBounds(AccessibleElement item)
    {
        return Tree?.FindArea(item) is { } area
            ? _control.FindWindowBounds(area)
            : default;
    }

    public bool IsVisible(AccessibleElement item)
    {
        return Tree?.FindArea(item) is { } area && _control.IsAreaVisible(area);
    }

    public bool HasFocus(StyleTarget target)
    {
        return _focusOwner is { IsFocused: true } && _control.FocusedTarget == target;
    }

    public bool CanFocus(StyleTarget target)
    {
        return _control.CanFocus(target);
    }

    public void ChangeFocus(StyleTarget target)
    {
        _control.FocusTarget(target);
    }

    public void ToggleDetails(Element element)
    {
        _control.ToggleDetails(element);
    }

    // Whether the user can work with a form field, or choose an option.
    public bool CanUseField(Element element)
    {
        if (element is OptionElement option)
        {
            return !option.IsActuallyDisabled && option.FindSelect() is { } select && _control.CanUseField(select);
        }

        return _control.CanUseField(element);
    }

    public void ChangeValue(Element field, string value)
    {
        _control.ChangeFieldValue(field, value);
    }

    public void ChooseOption(OptionElement option, OptionAction action)
    {
        _control.ChooseOption(option, action);
    }

    public bool IsListOpen(Element list)
    {
        return _control.IsListOpen(list);
    }

    public void ToggleList(Element list)
    {
        _control.ToggleList(list);
    }

    // Moves the focus of Avalonia to an element or a scroll control, so that screen readers
    // announce it. The area is its place in the control.
    public void MoveFocus(StyleTarget target, Rect area)
    {
        if (FindPeer(target) is not { } peer)
        {
            return;
        }

        var previousOwner = _focusOwner;
        _focusOwner = new PeerOwner { Focusable = true, FocusPeer = peer, Area = area };
        _layer.Add(_focusOwner);
        _focusOwner.Focus();
        if (previousOwner is not null)
        {
            Dispatcher.UIThread.Post(() => _layer.Remove(previousOwner));
        }
    }

    // The user has left the elements. The control itself has the focus again if one of them had it.
    public void EndFocus()
    {
        if (_focusOwner is not { } owner)
        {
            return;
        }

        _focusOwner = null;
        if (owner.IsFocused)
        {
            _control.Focus();
        }

        // Avalonia can still be processing a key that arrived at this control.
        Dispatcher.UIThread.Post(() => _layer.Remove(owner));
    }

    public List<ElementPeer> CreateChildren(AutomationPeer parent, List<AccessibleElement> items)
    {
        var peers = new List<ElementPeer>(items.Count);
        foreach (var item in items)
        {
            peers.Add(CreatePeer(parent, item));
        }

        return peers;
    }

    // Finds the elements that were there before. The result is null if all of them are still in the
    // same order.
    public List<ElementPeer>? UpdateChildren(AutomationPeer parent, List<ElementPeer> peers, List<AccessibleElement> items)
    {
        var previousPeers = new Dictionary<ElementKey, Queue<ElementPeer>>();
        foreach (var peer in peers)
        {
            var key = new ElementKey(peer.Item);
            if (!previousPeers.TryGetValue(key, out var queue))
            {
                queue = new Queue<ElementPeer>();
                previousPeers.Add(key, queue);
            }

            queue.Enqueue(peer);
        }

        var newPeers = new List<ElementPeer>(items.Count);
        var isChanged = items.Count != peers.Count;
        foreach (var item in items)
        {
            if (previousPeers.TryGetValue(new ElementKey(item), out var queue) && queue.TryDequeue(out var peer))
            {
                peer.Update(item);
            }
            else
            {
                peer = CreatePeer(parent, item);
            }

            isChanged = isChanged || peers[newPeers.Count] != peer;
            newPeers.Add(peer);
        }

        foreach (var queue in previousPeers.Values)
        {
            foreach (var peer in queue)
            {
                peer.Release();
            }
        }

        return isChanged
            ? newPeers
            : null;
    }

    public void ReleaseOwner(PeerOwner owner)
    {
        owner.PeerCount--;
        if (owner.PeerCount == 0 && owner != _owner)
        {
            _layer.Remove(owner);
        }
    }

    void IValueProvider.SetValue(string? value)
    {
        _control.ReplaceText(value ?? "");
    }

    protected override IReadOnlyList<AutomationPeer> GetChildrenCore()
    {
        _children ??= CreateChildren(this, Tree?.Root.Children ?? []);

        // Avalonia does not support messages on Linux, and the element would look like a text
        // there.
        return Announcer is null || OperatingSystem.IsLinux()
            ? _children
            : [.. _children, Announcer];
    }

    // The host can set another name, for example the subject of the message.
    protected override string? GetNameCore()
    {
        if (base.GetNameCore() is { Length: > 0 } name)
        {
            return name;
        }

        return _control.Document?.Title is { Length: > 0 } title
            ? title
            : Labels.Message;
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return _control.IsEditable
            ? AutomationControlType.Edit
            : ControlTypes.Find(ElementRole.Document);
    }

    protected override object? GetProviderCore(Type providerType)
    {
        return providerType == typeof(IValueProvider) && _control.IsEditable
            ? this
            : null;
    }

    private string FindValue()
    {
        return Tree is { } tree
            ? tree.GetLines(tree.Root.Content.Characters)
            : "";
    }

    private void Update()
    {
        _isUpdatePending = false;
        _tree = null;
        if (_children is { } children && UpdateChildren(this, children, Tree?.Root.Children ?? []) is { } newChildren)
        {
            _children = newChildren;
            InvalidateChildren();
        }

        if (_value is { } previousValue)
        {
            _value = FindValue();
            if (_value != previousValue)
            {
                RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, previousValue, _value);
            }
        }
    }

    private ElementPeer CreatePeer(AutomationPeer parent, AccessibleElement item)
    {
        if (_owner is null or { PeerCount: >= MaximumPeerCount })
        {
            _owner = CreateOwner();
        }

        return new ElementPeer(this, parent, _owner, item);
    }

    private PeerOwner CreateOwner()
    {
        var owner = new PeerOwner();
        _layer.Add(owner);
        return owner;
    }

    // Creates everything between the message and an element, too.
    private ElementPeer? FindPeer(StyleTarget target)
    {
        var path = new List<int>();
        if (Tree is not { } tree || !FindPath(tree.Root, target, path))
        {
            return null;
        }

        AutomationPeer peer = this;
        foreach (var index in path)
        {
            peer = peer.GetChildren()[index];
        }

        return peer as ElementPeer;
    }

    private static bool FindPath(AccessibleElement parent, StyleTarget target, List<int> path)
    {
        for (var i = 0; i < parent.Children.Count; i++)
        {
            path.Add(i);
            if (parent.Children[i].Target == target || FindPath(parent.Children[i], target, path))
            {
                return true;
            }

            path.RemoveAt(path.Count - 1);
        }

        return false;
    }

    // Two elements with the same key stand for the same part of the message.
    private readonly struct ElementKey : IEquatable<ElementKey>
    {
        private readonly Node? _node;
        private readonly StyleTarget? _part;
        private readonly ElementRole _role;

        public ElementKey(AccessibleElement item)
        {
            _node = item.Node;
            _part = item.Part;
            _role = item.Role;
        }

        public bool Equals(ElementKey other)
        {
            return _node == other._node && _part == other._part && _role == other._role;
        }

        public override bool Equals(object? obj)
        {
            return obj is ElementKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(_node, _part, _role);
        }
    }
}
