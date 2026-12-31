using System;
using System.Collections.Generic;

namespace HyperText.Style.Rules;

// A layer of the cascade: "@layer base { … }". Layers can contain others. The order is known after
// all rules were collected.
internal sealed class CascadeLayer
{
    private readonly List<CascadeLayer> _children = [];
    private readonly Dictionary<string, CascadeLayer> _childrenByName = new(StringComparer.Ordinal);

    // Later layers have a larger number.
    public int Order { get; private set; }

    // Finds or adds a layer inside of this one. The name can have several parts with dots between
    // them. A layer that does not have a name is always a new one.
    public CascadeLayer AddChild(string name)
    {
        if (name.Length == 0)
        {
            var anonymous = new CascadeLayer();
            _children.Add(anonymous);
            return anonymous;
        }

        var layer = this;
        foreach (var part in SplitName(name))
        {
            if (!layer._childrenByName.TryGetValue(part, out var child))
            {
                child = new CascadeLayer();
                layer._children.Add(child);
                layer._childrenByName.Add(part, child);
            }

            layer = child;
        }

        return layer;
    }

    // The rules directly in a layer win against those in the layers inside of it. The argument is
    // the first free number, and the result the next free one.
    public int AssignOrder(int order)
    {
        foreach (var child in _children)
        {
            order = child.AssignOrder(order);
        }

        Order = order;
        return order + 1;
    }

    // A dot after a backslash is a part of the name.
    private static List<string> SplitName(string name)
    {
        var parts = new List<string>();
        var start = 0;
        for (var i = 0; i < name.Length; i++)
        {
            if (name[i] is '\\')
            {
                i++;
            }
            else if (name[i] is '.')
            {
                parts.Add(name[start..i]);
                start = i + 1;
            }
        }

        parts.Add(name[start..]);
        return parts;
    }
}
