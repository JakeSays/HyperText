using Std.Html.Css;
using Std.Html.Css.Selectors;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Dom.Svg;
using Std.Html.Layout.Blocks;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Flexbox;
using Std.Html.Layout.Forms;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Grids;
using Std.Html.Layout.Inline;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Styles;
using Std.Html.Style;

namespace Std.Html.Layout.Boxes;

// A box that contains either blocks or lines, never both. It creates anonymous blocks where the document mixes them.
internal class LayoutBlock : LayoutBox
{
    private InlineContent? _inlineContent;
    private GridStyle? _gridStyle;

    // Whether all content is in lines. An empty block also counts.
    public bool HasInlineChildren { get; protected set; } = true;

    // Whether this block interrupts an inline element.
    public bool IsBlockInInline { get; }

    public bool IsListItem => Style.Box.Display.IsListItem && PseudoElement is null;

    // The number or bullet outside of the text, if this is a list item with one.
    public LayoutListMarker? Marker => Children is [LayoutListMarker marker, ..]
        ? marker
        : null;

    // Whether this is a text in an SVG image. Its characters can have places of their own.
    public bool IsSvgText => Source is SvgTextElement;

    // Whether at least one of the texts has a value for "ChunkStarts".
    public bool HasTextChunks { get; set; }

    // What is special about the block if it is a form field or a part of one, or null
    public FieldTraits? Traits { get; set; }

    // Whether the block has a line without any content. The user needs a place for the cursor in an empty editor.
    public bool HasLineIfEmpty => Traits is { KeepsLineIfEmpty: true } || IsEmptyEditor;

    private bool IsEmptyEditor => Source is HtmlElement { ContentEditable: EditingMode.Editable or EditingMode.PlainText } element
        && PseudoElement is null
        && element.Parent is not HtmlElement { IsContentEditable: true };

    // Whether the first line of this block is also that of the element. An anonymous block after another one does not have it.
    public bool CanContainFirstLine => !IsAnonymousBlock
        || Parent is null
        || Parent.Children[0] == this
        || (Parent.Children[0] is LayoutListMarker && Parent.Children[1] == this)
        || IsFlexOrGridItem;

    // The text and the inline boxes in one sequence. This only exists for a block with lines.
    public InlineContent InlineContent => _inlineContent ??= new InlineContent(this);

    // Whether the content results in lines. Floating and absolute boxes alone do not.
    public bool HasLines => HasInlineChildren && Children.Count > 0 && !InlineContent.IsBlockLevel;

    // The rows and columns in the style. This only matters for a grid.
    public GridStyle GridStyle => _gridStyle ??= new GridStyle(Style);

    // The places of the items from the last layout of a grid that is not a subgrid. Most often, the next one needs the same.
    public GridPlacement? GridPlacement { get; set; }

    public LayoutBlock(
        LayoutTree tree,
        Node? source,
        ComputedStyle style,
        LayoutBoxKind kind = LayoutBoxKind.Block,
        CssPseudoElement? pseudoElement = null,
        bool isBlockInInline = false)
        : base(tree, source, style, kind, pseudoElement)
    {
        IsBlockInInline = isBlockInInline;
    }

    public override void Add(LayoutNode child)
    {
        if (Kind is LayoutBoxKind.Flex or LayoutBoxKind.Grid)
        {
            AddItem(child);
            return;
        }

        var isMarker = child is LayoutBox { Kind: LayoutBoxKind.ListMarker };
        var isBlockLevel = !child.IsInlineLevel && !child.IsFloatingOrAbsolute;
        if (HasInlineChildren)
        {
            if (isBlockLevel)
            {
                WrapInlineChildren();
                HasInlineChildren = false;
            }
        }
        else if (!isBlockLevel)
        {
            if (LastChild is LayoutBlock { IsAnonymousBlock: true, IsBlockInInline: false } previous)
            {
                previous.Add(child);
                return;
            }

            if (child.IsInlineLevel && !isMarker)
            {
                // Floating and absolute boxes right before the text belong to its lines.
                var start = Children.Count;
                while (start > 0 && Children[start - 1].IsFloatingOrAbsolute)
                {
                    start--;
                }

                var block = CreateAnonymousBlock();
                Wrap(block, start, Children.Count - start);
                block.Add(child);
                return;
            }
        }

        base.Add(child);
    }

    public LayoutUnit FindLineHeight()
    {
        return Style.GetLineHeight(Tree.Fonts.GetMetrics(Style));
    }

    public override LayoutUnit FindDefaultContentInlineSize()
    {
        return Traits?.FindInlineSize(this) ?? LayoutUnit.Indefinite;
    }

    public override LayoutUnit FindDefaultContentBlockSize(bool hasChildSizes)
    {
        return Traits?.FindBlockSize(this, hasChildSizes) ?? LayoutUnit.Indefinite;
    }

    protected override LayoutResult Layout(ConstraintSpace space, BoxGeometry geometry)
    {
        return Kind switch
        {
            LayoutBoxKind.Flex => new FlexLayoutAlgorithm(this, space, geometry).Layout(),
            LayoutBoxKind.Grid => new GridLayoutAlgorithm(this, space, geometry).Layout(),
            _ => BlockLayoutAlgorithm.Layout(this, space, geometry),
        };
    }

    protected override MinMaxSizesResult MeasureContent(
        ConstraintSpace space,
        BoxGeometry geometry,
        LayoutUnit floatLeftSize,
        LayoutUnit floatRightSize)
    {
        return Kind switch
        {
            LayoutBoxKind.Flex => new FlexLayoutAlgorithm(this, space, geometry).ComputeMinMaxSizes(),
            LayoutBoxKind.Grid => new GridLayoutAlgorithm(this, space, geometry).ComputeMinMaxSizes(),
            _ => new BlockLayoutAlgorithm(this, space, geometry).ComputeMinMaxSizes(floatLeftSize, floatRightSize),
        };
    }

    // The limits of a grid decide how many columns "repeat(auto-fill, …)" creates, and those of a flexbox where a column ends. So the
    // content can have another width each time.
    protected override bool CanCacheSizes()
    {
        if (!base.CanCacheSizes())
        {
            return false;
        }

        var hasVariableHeight = Style.LogicalMinHeight.HasPercentageOrStretch || Style.LogicalMaxHeight.HasPercentageOrStretch;
        var hasVariableWidth = Style.LogicalMinWidth.HasPercentageOrStretch || Style.LogicalMaxWidth.HasPercentageOrStretch;
        return Kind switch
        {
            LayoutBoxKind.Flex => !hasVariableHeight || new FlexStyle(Style) is not { IsColumn: true, HasSeveralLines: true },
            LayoutBoxKind.Grid => !hasVariableWidth && (Style.LogicalAspectRatio is null || !hasVariableHeight),
            _ => true,
        };
    }

    protected override bool FindFormattingContext()
    {
        if (Kind is not LayoutBoxKind.Block)
        {
            return true;
        }

        var display = Style.Box.Display;
        return IsInlineLevel
            || IsFloatingOrAbsolute
            || IsScrollContainer
            || IsFlexOrGridItem
            || IsDocumentElement
            || IsSemiReplaced
            || Parent is null
            || Parent.Style.Text.WritingMode != Style.Text.WritingMode
            || display.Inside is CssValueKeyword.FlowRoot
            || !BoxAlignment.Create(Style.Flex.AlignContent).IsNormal
            || Style.HasLineClamp
            || Style.HasColumns;
    }

    private void AddItem(LayoutNode child)
    {
        HasInlineChildren = false;
        if (!child.IsInlineLevel && !NeedsTable(child))
        {
            Append(child);
            return;
        }

        // Text in a flexbox is an item of its own. In an old flexbox, parts of a table also belong to it.
        if (LastChild is not LayoutBlock { IsAnonymousBlock: true } block)
        {
            block = CreateAnonymousBlock();
            Append(block);
        }

        block.Add(child);
    }

    // Puts anonymous blocks around the lines, because a block follows.
    private void WrapInlineChildren()
    {
        var index = 0;
        while (index < Children.Count)
        {
            var count = 0;
            var hasInline = false;
            while (index + count < Children.Count && Children[index + count] is not LayoutBox { Kind: LayoutBoxKind.ListMarker })
            {
                hasInline |= Children[index + count].IsInlineLevel;
                count++;
            }

            if (hasInline)
            {
                Wrap(CreateAnonymousBlock(), index, count);
                count = 1;
            }

            index += count + 1;
        }
    }

    private LayoutBlock CreateAnonymousBlock()
    {
        return new LayoutBlock(Tree, null, Tree.Styles.GetAnonymousBlock(Style));
    }
}
