using System.Collections.Generic;
using System.Collections.Immutable;

namespace HyperText.Dom.Events;

// Finds all places that an event visits, before the first listener is called. Later changes of the
// tree do not affect the path.
internal sealed class EventPathBuilder
{
    private const string ClickType = "click";

    private readonly Event _event;
    private readonly EventTarget _target;
    private readonly ImmutableArray<EventPathItem>.Builder _items = ImmutableArray.CreateBuilder<EventPathItem>();
    private readonly Retargeter _otherTarget;
    private readonly ImmutableArray<Retargeter> _touchTargets;
    private readonly bool _isActivation;

    // The root of the tree that the event started in. An event that is not composed does not leave
    // it.
    private readonly Node? _firstRoot;

    // How many shadow trees the path has entered through slots, and has not left yet. The target is
    // outside of them.
    private int _slotTreeCount;

    // What the listeners at the current place see as the target.
    private EventTarget _visibleTarget;

    // The element whose default action a click runs: the target or the closest one around it that
    // has such an action.
    public EventTarget? ActivationTarget { get; private set; }

    public EventPathBuilder(Event dispatchedEvent, EventTarget target)
    {
        _event = dispatchedEvent;
        _target = target;
        _visibleTarget = target;
        _otherTarget = new Retargeter(dispatchedEvent.OtherTarget);
        var touchTargets = ImmutableArray.CreateBuilder<Retargeter>();
        foreach (var touchTarget in dispatchedEvent.TouchTargets)
        {
            touchTargets.Add(new Retargeter(touchTarget));
        }

        _touchTargets = touchTargets.DrainToImmutable();
        _isActivation = dispatchedEvent is MouseEvent && dispatchedEvent.Type is ClickType;
        if (target is Node node)
        {
            _firstRoot = node.GetRoot();
            EnterTrees(_firstRoot);
        }
    }

    // The result is empty if the event does not concern this target. An example is a pointer that
    // moves between two nodes of the same shadow tree: from the outside, it does not leave the
    // host.
    public ImmutableArray<EventPathItem> Build()
    {
        if (_otherTarget.Target == _target && _event.OtherTarget != _target)
        {
            return [];
        }

        AddTarget(_target);
        var current = _target;
        while (true)
        {
            var slot = (current as Node)?.AssignedSlot;
            if (slot is not null)
            {
                EnterTree(slot.GetRoot());
                _slotTreeCount++;
                AddPlace(slot, slot.GetRoot() is ShadowRoot { Options.Mode: ShadowRootMode.Closed });
                current = slot;
                continue;
            }

            if (FindParent(current) is not { } parent)
            {
                break;
            }

            if (current is ShadowRoot)
            {
                LeaveTree();
                if (_slotTreeCount == 0)
                {
                    if (parent == _otherTarget.Target)
                    {
                        break;
                    }

                    AddTarget(parent);
                    current = parent;
                    continue;
                }

                _slotTreeCount--;
            }

            AddPlace(parent, false);
            current = parent;
        }

        return _items.DrainToImmutable();
    }

    private EventTarget? FindParent(EventTarget current)
    {
        return current switch
        {
            ShadowRoot root => _event.IsComposed || root != _firstRoot
                ? root.Host
                : null,
            Node node => node.Parent,
            _ => current.GetEventParent(_event),
        };
    }

    // The target itself, or the host of the shadow tree that contains the target.
    private void AddTarget(EventTarget target)
    {
        if (_isActivation && ActivationTarget is null && target.HasActivationBehavior)
        {
            ActivationTarget = target;
        }

        _visibleTarget = target;
        Add(target, true, false);
    }

    private void AddPlace(EventTarget place, bool isSlotInClosedTree)
    {
        if (_isActivation && _event.Bubbles && ActivationTarget is null && place.HasActivationBehavior)
        {
            ActivationTarget = place;
        }

        Add(place, false, isSlotInClosedTree);
    }

    private void Add(EventTarget listener, bool isAtTarget, bool isSlotInClosedTree)
    {
        var touchTargets = _touchTargets.IsEmpty
            ? []
            : GetTouchTargets();
        _items.Add(new EventPathItem(listener, _visibleTarget, isAtTarget, _otherTarget.Target, touchTargets, isSlotInClosedTree));
    }

    private ImmutableArray<EventTarget> GetTouchTargets()
    {
        var targets = ImmutableArray.CreateBuilder<EventTarget>(_touchTargets.Length);
        foreach (var target in _touchTargets)
        {
            targets.Add(target.Target!);
        }

        return targets.MoveToImmutable();
    }

    // Reports all trees around the target, beginning with the outermost one.
    private void EnterTrees(Node innermostRoot)
    {
        var roots = new Stack<Node>();
        roots.Push(innermostRoot);
        while (roots.Peek() is ShadowRoot { Host: { } host })
        {
            roots.Push(host.GetRoot());
        }

        foreach (var root in roots)
        {
            EnterTree(root);
        }
    }

    private void EnterTree(Node root)
    {
        _otherTarget.EnterTree(root);
        foreach (var target in _touchTargets)
        {
            target.EnterTree(root);
        }
    }

    private void LeaveTree()
    {
        _otherTarget.LeaveTree();
        foreach (var target in _touchTargets)
        {
            target.LeaveTree();
        }
    }
}
