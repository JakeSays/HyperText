using System;
using HyperText.Css.Selectors;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Boxes;

// An image or something else with a size of its own.
internal sealed class LayoutReplaced : LayoutBox
{
    // Whether the width of the box decides about the file of the image.
    private readonly bool _needsLayoutWidth;

    // What the box displays. The content is null while the host has not delivered an image yet.
    public ReplacedContent? Content { get; private set; }

    public LayoutUnit? NaturalInlineSize => Containment.HasFlag(Containment.InlineSize)
        ? FindStyledContentInlineSize().ClampIndefiniteToZero()
        : FindNaturalSize(Style.Direction.IsHorizontal);

    public LayoutUnit? NaturalBlockSize => Containment.HasFlag(Containment.BlockSize)
        ? FindStyledContentBlockSize().ClampIndefiniteToZero()
        : FindNaturalSize(!Style.Direction.IsHorizontal);

    private LayoutUnit? NaturalWidth => Content?.Width is { } width
        ? LayoutUnit.Round(width * Style.EffectiveZoom)
        : null;

    private LayoutUnit? NaturalHeight => Content?.Height is { } height
        ? LayoutUnit.Round(height * Style.EffectiveZoom)
        : null;

    public LayoutReplaced(
        LayoutTree tree,
        Node? source,
        ComputedStyle style,
        ReplacedContent? content,
        CssPseudoElement? pseudoElement = null,
        bool needsLayoutWidth = false)
        : base(tree, source, style, LayoutBoxKind.Replaced, pseudoElement)
    {
        Content = content;
        _needsLayoutWidth = needsLayoutWidth;
    }

    // The ratio of the style if it does not contain the word "auto", or else that of the content.
    public LogicalSize? FindAspectRatio()
    {
        var styleRatio = Style.LogicalAspectRatio;
        if (Style.Box.AspectRatio is CssRatioValue && styleRatio is not null)
        {
            return styleRatio;
        }

        var ignoresContent = (Containment & Containment.Size) != Containment.None;
        if (!ignoresContent && Content?.FindRatio() is { } ratio)
        {
            return Style.Direction.ToLogical(FindViewBox()?.Size ?? ratio);
        }

        return styleRatio;
    }

    // The part of the image that is there for the layout and the painter, relative to the whole
    // image with its natural size. The result is null if that is the whole image.
    public PhysicalRect? FindViewBox()
    {
        return Content?.Image is not null && NaturalWidth is { } width && NaturalHeight is { } height
            ? ObjectViewBox.Find(Style, new PhysicalSize(width, height))
            : null;
    }

    private LayoutUnit? FindNaturalSize(bool isWidth)
    {
        if (FindViewBox() is { } viewBox)
        {
            return isWidth
                ? viewBox.Size.Width
                : viewBox.Size.Height;
        }

        return isWidth
            ? NaturalWidth
            : NaturalHeight;
    }

    public override void Add(LayoutNode child)
    {
        throw new InvalidOperationException("The content does not come from the document.");
    }

    protected override LayoutResult Layout(ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        if (_needsLayoutWidth && Source is Element image)
        {
            var contentSize = Style.Direction.IsHorizontal
                ? geometry.BorderBoxSize.Inline - geometry.BorderPadding.InlineSum
                : geometry.BorderBoxSize.Block - geometry.BorderPadding.BlockSum;
            var width = LayoutUnit.FromPixels(contentSize.ToSingle() / Style.EffectiveZoom).ToNearestInteger();
            Content = Tree.Images.FindContent(image, width) ?? ReplacedContent.Missing;
        }

        var builder = new BoxFragmentBuilder(this, space, geometry)
        {
            LineOffset = space.FlowOffset.Line,
            BlockOffset = space.FlowOffset.Block,
            ExclusionSpace = space.ExclusionSpace,
            IntrinsicBlockSize = geometry.BorderBoxSize.Block,
        };
        if (Content is { IsPostponed: true })
        {
            AddPlaceholder(builder, geometry);
        }

        return builder.Build();
    }

    // The boxes depend on the size, so each layout creates new ones. They only exist for the
    // painter.
    private void AddPlaceholder(BoxFragmentBuilder builder, BoxGeometry geometry)
    {
        var size = geometry.BorderBoxSize.Shrink(geometry.BorderPadding);
        if (ImagePlaceholder.CreateContent(this, size) is not { } box)
        {
            return;
        }

        var space = new ConstraintSpaceBuilder(Style.Direction, true) { AvailableSize = size, IsFixedInlineSize = true, IsFixedBlockSize = true };
        builder.AddResult(box.Layout(space.Build()), geometry.BorderPadding.StartOffset);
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
