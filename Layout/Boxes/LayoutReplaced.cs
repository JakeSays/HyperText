using System;
using Std.Html.Css.Selectors;
using Std.Html.Css.Values;
using Std.Html.Dom;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Styles;
using Std.Html.Style;

namespace Std.Html.Layout.Boxes;

// An image or something else with a size of its own.
internal sealed class LayoutReplaced : LayoutBox
{
    // What the box displays. The content is null while the host has not delivered an image yet.
    public ReplacedContent? Content { get; }

    public LayoutUnit? NaturalInlineSize => Style.Direction.IsHorizontal
        ? NaturalWidth
        : NaturalHeight;

    public LayoutUnit? NaturalBlockSize => Style.Direction.IsHorizontal
        ? NaturalHeight
        : NaturalWidth;

    private LayoutUnit? NaturalWidth => Content?.Width is { } width
        ? LayoutUnit.FromPixels(width * Style.EffectiveZoom)
        : null;

    private LayoutUnit? NaturalHeight => Content?.Height is { } height
        ? LayoutUnit.FromPixels(height * Style.EffectiveZoom)
        : null;

    public LayoutReplaced(LayoutTree tree, Node? source, ComputedStyle style, ReplacedContent? content, CssPseudoElement? pseudoElement = null)
        : base(tree, source, style, LayoutBoxKind.Replaced, pseudoElement)
    {
        Content = content;
    }

    // The ratio of the style if it does not contain the word "auto", or else that of the content.
    public LogicalSize? FindAspectRatio()
    {
        var styleRatio = Style.LogicalAspectRatio;
        if (Style.Box.AspectRatio is CssRatioValue && styleRatio is not null)
        {
            return styleRatio;
        }

        if (Content?.FindRatio() is { } ratio)
        {
            return Style.Direction.ToLogical(ratio);
        }

        return styleRatio;
    }

    public override void Add(LayoutNode child)
    {
        throw new InvalidOperationException("The content does not come from the document.");
    }

    protected override LayoutResult Layout(ConstraintSpace space, BoxGeometry geometry)
    {
        var builder = new BoxFragmentBuilder(this, space, geometry)
        {
            LineOffset = space.FlowOffset.Line,
            BlockOffset = space.FlowOffset.Block,
            ExclusionSpace = space.ExclusionSpace,
            IntrinsicBlockSize = geometry.BorderBoxSize.Block,
        };
        return builder.Build();
    }

    protected override MinMaxSizesResult MeasureContent(
        ConstraintSpace space,
        BoxGeometry geometry,
        LayoutUnit floatLeftSize,
        LayoutUnit floatRightSize)
    {
        return new MinMaxSizesResult(new MinMaxSizes(geometry.BorderBoxSize.Inline));
    }
}
