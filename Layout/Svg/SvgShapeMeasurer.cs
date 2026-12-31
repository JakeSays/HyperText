using System.Collections.Generic;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Timelines;

namespace HyperText.Layout.Svg;

// The places of the elements in one SVG image
internal sealed class SvgShapeMeasurer : ShapeMeasurer
{
    private readonly Dictionary<SvgElement, SvgNode> _nodes = [];

    // The place of the image in its box, in pixels of the screen
    private readonly PhysicalOffset _offset;

    private SvgShapeMeasurer(PhysicalOffset offset)
    {
        _offset = offset;
    }

    // The scene has to contain the box, whose layout is complete.
    public static ShapeMeasurer Create(LayoutBox box, SvgScene scene)
    {
        if (box is not { Source: SvgRootElement image, LastResult.Box: { } fragment })
        {
            return Empty;
        }

        var edges = fragment.Borders + fragment.Padding;
        var measurer = new SvgShapeMeasurer(new PhysicalOffset(edges.Left, edges.Top));
        measurer.AddNodes(scene.GetRoot(image));
        return measurer;
    }

    // Chrome always uses the corner of the image for most kinds of elements, but the standard means
    // the area of the element itself.
    public override PhysicalRect Measure(SvgElement element)
    {
        if (!_nodes.TryGetValue(element, out var node))
        {
            return new PhysicalRect(_offset, default);
        }

        var bounds = node is SvgTextSpan span
            ? span.FindOwnBounds()
            : node.StrokeBounds ?? default;
        return bounds.Transform(node.FindScreenTransform()).ToPhysicalRect().Move(_offset);
    }

    // The copies of the element "use" do not count, because their originals are elsewhere.
    private void AddNodes(SvgRoot root)
    {
        var nodes = new Stack<SvgNode>();
        nodes.Push(root);
        while (nodes.TryPop(out var node))
        {
            _nodes.TryAdd(node.Element, node);
            switch (node)
            {
                case SvgContainer { Element: not SvgUseElement } container:
                    foreach (var child in container.Children)
                    {
                        nodes.Push(child);
                    }

                    break;
                case SvgText text:
                    AddSpans(text.Root, nodes);
                    break;
                case SvgTextSpan span:
                    AddSpans(span, nodes);
                    break;
                default:
                    break;
            }
        }
    }

    private static void AddSpans(SvgTextSpan span, Stack<SvgNode> nodes)
    {
        foreach (var part in span.Content)
        {
            if (part is SvgTextSpan child)
            {
                nodes.Push(child);
            }
        }
    }
}
