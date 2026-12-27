using System.Collections.Generic;
using Std.Html.Dom.Svg;

namespace Std.Html.Painting.Effects;

// The effects of an element between the start and the end of its drawing. The parts at the end depend on this.
internal sealed class EffectScope
{
    public EffectTarget Target { get; }

    // The clip paths that are too complex for a path, for example because they contain text
    public List<SvgClipPathElement> ClipMasks { get; }

    public bool HasMask { get; }

    // Whether the element is on a layer of its own.
    public bool HasLayer { get; }

    // Whether the element is on another layer for its filter.
    public bool HasFilter { get; }

    public EffectScope(EffectTarget target, List<SvgClipPathElement> clipMasks, bool hasMask, bool hasLayer, bool hasFilter = false)
    {
        HasFilter = hasFilter;
        Target = target;
        ClipMasks = clipMasks;
        HasMask = hasMask;
        HasLayer = hasLayer;
    }
}
