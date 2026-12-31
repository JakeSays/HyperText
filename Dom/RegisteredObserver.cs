using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace HyperText.Dom;

// The connection of a mutation observer with one node. A removed node keeps the observers of its
// former ancestors until the next report, so that changes to it in between are not lost. Such a
// connection is transient.
internal sealed class RegisteredObserver
{
    // Very few nodes are observed, so this is not a field of the nodes.
    private static readonly ConditionalWeakTable<Node, List<RegisteredObserver>> Registrations = [];

    private readonly MutationObserver _observer;
    private readonly bool _isTransient;
    private MutationObserverOptions _options;

    private RegisteredObserver(MutationObserver observer, MutationObserverOptions options, bool isTransient)
    {
        _observer = observer;
        _options = options;
        _isTransient = isTransient;
    }

    // The result is false if the observer was connected with the node already.
    public static bool Register(Node node, MutationObserver observer, MutationObserverOptions options)
    {
        var registrations = Registrations.GetOrCreateValue(node);
        foreach (var registration in registrations)
        {
            if (registration._observer == observer && !registration._isTransient)
            {
                registration._options = options;
                return false;
            }
        }

        registrations.Add(new RegisteredObserver(observer, options, false));
        return true;
    }

    public static void Unregister(Node node, MutationObserver observer)
    {
        if (Registrations.TryGetValue(node, out var registrations))
        {
            registrations.RemoveAll(registration => registration._observer == observer);
        }
    }

    public static void UnregisterTransient(Node node, MutationObserver observer)
    {
        if (Registrations.TryGetValue(node, out var registrations))
        {
            registrations.RemoveAll(registration => registration._observer == observer && registration._isTransient);
        }
    }

    public static void FollowRemovedNode(Node node, ContainerNode formerParent)
    {
        for (Node? ancestor = formerParent; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (!Registrations.TryGetValue(ancestor, out var registrations))
            {
                continue;
            }

            foreach (var registration in registrations)
            {
                if (registration._options.ObservesSubtree)
                {
                    var transient = new RegisteredObserver(registration._observer, registration._options, true);
                    Registrations.GetOrCreateValue(node).Add(transient);
                    registration._observer.AddTransientNode(node);
                }
            }
        }
    }

    public static void RecordTreeChange(ContainerNode target, ReadOnlySpan<Node> addedNodes, ReadOnlySpan<Node> removedNodes, Node? previous, Node? next)
    {
        var observers = FindObservers(target, options => options.ObservesChildren, _ => false);
        if (observers.Count == 0)
        {
            return;
        }

        var record = new MutationRecord(MutationKind.ChildList, target, [.. addedNodes], [.. removedNodes], previous, next, null, null);
        foreach (var observer in observers.Keys)
        {
            observer.AddRecord(record);
        }
    }

    public static void RecordAttributeChange(Element target, AttributeName name, string? oldValue)
    {
        var observers = FindObservers(target, options => options.IncludesAttribute(name), options => options.KeepsAttributeValues);
        AddRecords(observers, MutationKind.Attributes, target, name, oldValue);
    }

    public static void RecordTextChange(CharacterData target, string oldValue)
    {
        var observers = FindObservers(target, options => options.ObservesText, options => options.KeepsText);
        AddRecords(observers, MutationKind.CharacterData, target, null, oldValue);
    }

    private static void AddRecords(OrderedDictionary<MutationObserver, bool> observers, MutationKind kind, Node target, AttributeName? name, string? oldValue)
    {
        foreach (var observer in observers)
        {
            var value = observer.Value
                ? oldValue
                : null;
            var record = new MutationRecord(kind, target, [], [], null, null, name, value);
            observer.Key.AddRecord(record);
        }
    }

    // The value of each observer is true if it requested the former value.
    private static OrderedDictionary<MutationObserver, bool> FindObservers(Node target, Func<MutationObserverOptions, bool> isIncluded, Func<MutationObserverOptions, bool> isValueKept)
    {
        var observers = new OrderedDictionary<MutationObserver, bool>();
        for (var node = target; node is not null; node = node.Parent)
        {
            if (!Registrations.TryGetValue(node, out var registrations))
            {
                continue;
            }

            foreach (var registration in registrations)
            {
                var options = registration._options;
                if ((node == target || options.ObservesSubtree) && isIncluded(options))
                {
                    observers.TryGetValue(registration._observer, out var isKept);
                    observers[registration._observer] = isKept || isValueKept(options);
                }
            }
        }

        return observers;
    }
}
