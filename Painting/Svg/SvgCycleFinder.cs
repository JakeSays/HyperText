using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HyperText.Css.Values;
using HyperText.Dom.Svg;

namespace HyperText.Painting.Svg;

// Finds elements that would have to draw themselves again and again, such as a pattern whose shapes are filled with it. Nothing
// can use them.
internal sealed class SvgCycleFinder
{
    private readonly SvgScene _scene;
    private readonly Dictionary<SvgElement, bool> _results = [];

    // The elements between the first one and the current one
    private readonly HashSet<SvgElement> _current = [];

    public SvgCycleFinder(SvgScene scene)
    {
        _scene = scene;
    }

    public bool HasCycle(SvgElement resource)
    {
        if (_results.TryGetValue(resource, out var hasCycle))
        {
            return hasCycle;
        }

        // Very long chains count as cycles as well.
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack() || !_current.Add(resource))
        {
            return true;
        }

        var content = _scene.GetContent(resource);
        var result = (resource is SvgMarkerElement or SvgClipPathElement && HasCycleInStyle(content)) || HasCycleInChildren(content);
        _current.Remove(resource);
        _results[resource] = result;
        return result;
    }

    private bool HasCycleInChildren(SvgContainer container)
    {
        foreach (var child in container.Children)
        {
            if (HasCycleInStyle(child) || (child is SvgContainer childContainer && HasCycleInChildren(childContainer)))
            {
                return true;
            }
        }

        return false;
    }

    private bool HasCycleInStyle(SvgNode node)
    {
        var shape = node.Style.Shape;
        var effect = node.Style.Effect;
        return HasCycle<SvgClipPathElement>(node, effect.ClipPath)
            || HasCycle<SvgMaskElement>(node, effect.MaskImage)
            || HasCycle<SvgPatternElement>(node, shape.Fill)
            || HasCycle<SvgPatternElement>(node, shape.Stroke)
            || HasCycle<SvgMarkerElement>(node, shape.MarkerStart)
            || HasCycle<SvgMarkerElement>(node, shape.MarkerMid)
            || HasCycle<SvgMarkerElement>(node, shape.MarkerEnd);
    }

    private bool HasCycle<TResource>(SvgNode node, CssValue value)
        where TResource : SvgElement
    {
        switch (value)
        {
            case CssUrlValue url:
                return _scene.References.FindElement<TResource>(node.Element, url) is { } resource && resource.Scene.HasCycle(resource.Element);
            case CssListValue list:
                foreach (var item in list.Values)
                {
                    if (HasCycle<TResource>(node, item))
                    {
                        return true;
                    }
                }

                return false;
            default:
                return false;
        }
    }
}
