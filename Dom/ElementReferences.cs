using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace HyperText.Dom;

// Attributes such as "aria-labelledby" contain IDs of other elements. Code can also connect the
// elements directly, which does not need IDs and works across the borders of shadow trees. This
// class keeps the direct connections of one element.
internal sealed class ElementReferences
{
    private readonly Dictionary<HtmlAttribute, WeakReference<Element>[]> _targets = [];

    public void Set(HtmlAttribute attribute, ReadOnlySpan<Element> targets)
    {
        var references = new WeakReference<Element>[targets.Length];
        for (var i = 0; i < targets.Length; i++)
        {
            references[i] = new WeakReference<Element>(targets[i]);
        }

        _targets[attribute] = references;
    }

    public void Remove(HtmlAttribute attribute)
    {
        _targets.Remove(attribute);
    }

    // The result is the default value if code has not connected the elements.
    public ImmutableArray<Element> GetReferencedElements(Element source, HtmlAttribute attribute)
    {
        if (!_targets.TryGetValue(attribute, out var references))
        {
            return default;
        }

        var targets = ImmutableArray.CreateBuilder<Element>(references.Length);
        foreach (var reference in references)
        {
            if (reference.TryGetTarget(out var target) && IsVisible(source, target))
            {
                targets.Add(target);
            }
        }

        return targets.DrainToImmutable();
    }

    // The target has to be in the same tree as the source or in a tree around it. Otherwise, code
    // could look into the shadow trees of others.
    private static bool IsVisible(Element source, Element target)
    {
        var targetRoot = target.GetRoot();
        if (targetRoot == target)
        {
            return false;
        }

        var root = source.GetRoot();
        while (root != targetRoot)
        {
            if (root is not ShadowRoot { Host: { } host })
            {
                return false;
            }

            root = host.GetRoot();
        }

        return true;
    }
}
