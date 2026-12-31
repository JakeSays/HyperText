using System.Collections.Generic;
using HyperText.Dom.Svg;
using HyperText.Layout.Svg;

namespace HyperText.Painting.Effects;

// The effects of an element between the start and the end of its drawing. The parts at the end
// depend on this.
internal sealed class EffectScope
{
    public EffectTarget Target { get; }

    // The clip paths that are too complex for a path, for example because they contain text
    public List<SvgReference<SvgClipPathElement>> ClipMasks { get; }

    public bool HasMask { get; }

    // Whether the element is on a layer of its own.
    public bool HasLayer { get; }

    // Whether the element is on another layer for its filter.
    public bool HasFilter { get; }

    // Whether the layer of the element also contains what is behind it.
    public bool HasBackdrop { get; }

    public EffectScope(
        EffectTarget target,
        List<SvgReference<SvgClipPathElement>> clipMasks,
        bool hasMask,
        bool hasLayer,
        bool hasFilter = false,
        bool hasBackdrop = false)
    {
        HasBackdrop = hasBackdrop;
        HasFilter = hasFilter;
        Target = target;
        ClipMasks = clipMasks;
        HasMask = hasMask;
        HasLayer = hasLayer;
    }
}
