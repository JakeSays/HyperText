using System.Collections.Generic;
using System.Numerics;
using HyperText.Layout.Boxes;

namespace HyperText.Painting.Pages;

// What a person can see on a page
internal sealed class VisibleContent
{
    // The boxes and texts. Inline elements such as "span" are not among them, but their texts are.
    public HashSet<LayoutNode> Nodes { get; } = [];

    // Texts that a person cannot see, but that keep other content apart. Each has the sizes of its
    // parts in CSS pixels, one for each line. The height is that of the whole line.
    public Dictionary<LayoutNode, List<Vector2>> HiddenLines { get; } = [];
}
