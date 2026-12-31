using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;
using HyperText.Layout.Blocks;
using HyperText.Layout.Columns;
using HyperText.Layout.Constraints;
using HyperText.Layout.Flexbox;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Grids;
using HyperText.Layout.Inline;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Boxes;

// A box that contains either blocks or lines, never both. It creates anonymous blocks where the
// document mixes them.
internal class LayoutBlock : LayoutBox
{
    private InlineContent? _inlineContent;
    private GridStyle? _gridStyle;

    // Whether all content is in lines. An empty block also counts.
    public bool HasInlineChildren { get; protected set; } = true;

    // The anonymous box around the content of an element with columns, or null for all other boxes.
    // Each column is one fragment of it.
    public LayoutBlock? ColumnContent { get; }

    public bool IsColumnContent => Parent is LayoutBlock { ColumnContent: { } content } && content == this;

    // The style that decides about the children of this block. In columns, this is that of the
    // element.
    public ComputedStyle ContentStyle => IsColumnContent
        ? Parent!.Style
        : Style;

    // Whether this block interrupts an inline element.
    public bool IsBlockInInline { get; }

    public bool IsListItem => Style.Box.Display.IsListItem && PseudoElement is null or CssPseudoElement.Before or CssPseudoElement.After;

    // The number or bullet outside of the text, if this is a list item with one.
    public LayoutListMarker? Marker => Children is [LayoutListMarker marker, ..]
        ? marker
        : null;

    // Whether this is a text in an SVG image. Its characters can have places of their own.
    public bool IsSvgText => Source is SvgTextElement;

    // Whether at least one of the texts has a value for "ChunkStarts".
    public bool HasTextChunks { get; set; }

    // Whether "::first-letter" of this block applies to a letter in it.
    public bool HasFirstLetter { get; set; }

    // What is special about the block if it is a form field or a part of one, or null
    public FieldTraits? Traits { get; set; }

    // Whether the block has a line even if it is empty. The user needs a place for the cursor in an
    // empty editor.
    public bool HasLineIfEmpty => IsColumnContent
        ? ((LayoutBlock)Parent!).HasLineIfEmpty
        : Traits is { KeepsLineIfEmpty: true } || IsEmptyEditor;

    public override bool IsQuirkyContainer => IsColumnContent
        ? ((LayoutBlock)Parent!).IsQuirkyContainer
        : base.IsQuirkyContainer;

    private bool IsEmptyEditor => Source is HtmlElement { ContentEditable: EditingMode.Editable or EditingMode.PlainText } element
        && PseudoElement is null
        && element.Parent is not HtmlElement { IsContentEditable: true };

    // Whether the first line of this block is also that of the element. An anonymous block after
    // another one does not have it.
    public bool CanContainFirstLine => !IsAnonymousBlock
        || Parent is null
        || Parent.Children[0] == this
        || (Parent.Children[0] is LayoutListMarker && Parent.Children[1] == this)
        || IsFlexOrGridItem;

    // Whether this is a first letter with the property "initial-letter". The box is only as large
    // as the visible part of its text.
    public bool IsInitialLetter { get; set; }

    // Whether the characters in this box share the place of a single one in a vertical line,
    // because of the property "text-combine-upright".
    public bool IsCombinedText { get; set; }

    // The width and the height of the place for combined characters
    public LayoutUnit CombinedTextSize => LayoutUnit.Round(Style.Font.FontSize);

    // The text and the inline boxes in one sequence. This only exists for a block with lines.
    public InlineContent InlineContent => _inlineContent ??= new InlineContent(this);

    // Whether the content results in lines. Floating and absolute boxes alone do not.
    public bool HasLines => HasInlineChildren && Children.Count > 0 && !InlineContent.IsBlockLevel;

    // The rows and columns in the style. This only matters for a grid.
    public GridStyle GridStyle => _gridStyle ??= new GridStyle(Style);

    // The places of the items from the last layout of a grid that is not a subgrid. Most often, the
    // next one needs the same.
    public GridPlacement? GridPlacement { get; set; }

    // The items of a flexbox or grid in the order that the property "reading-flow" defines, or null
    // for the order of the document
    public List<LayoutBox>? ReadingItems { get; set; }

    // The content of a "fieldset" element contains the boxes that relate to the element.
    public override bool ContainsFixedBoxes => Parent is LayoutFieldset fieldset && fieldset.Content == this
        ? fieldset.ContainsFixedBoxes
        : base.ContainsFixedBoxes;

    public override bool ContainsAbsoluteBoxes => Parent is LayoutFieldset fieldset && fieldset.Content == this
        ? fieldset.ContainsAbsoluteBoxes
        : base.ContainsAbsoluteBoxes;

    protected override bool CanBreak => Kind is not LayoutBoxKind.ListMarker;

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
        if (CanHaveColumns())
        {
            ColumnContent = new LayoutBlock(tree, null, tree.Styles.GetAnonymousBlock(style)) { HasInlineChildren = false };
            HasInlineChildren = false;
            Append(ColumnContent);
        }
    }

    public override void Add(LayoutNode child)
    {
        if (ColumnContent is not null)
        {
            AddToColumns(child);
            return;
        }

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

    protected override LayoutResult Layout(ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        if (Kind is LayoutBoxKind.Flex)
        {
            return FlexLayoutAlgorithm.Layout(this, space, geometry, input);
        }

        if (Kind is LayoutBoxKind.Grid)
        {
            return GridLayoutAlgorithm.Layout(this, space, geometry, input);
        }

        return ColumnContent is null
            ? BlockLayoutAlgorithm.Layout(this, space, geometry, input)
            : ColumnLayoutAlgorithm.Layout(this, space, geometry, input);
    }

    protected override MinMaxSizesResult MeasureContent(
        ConstraintSpace space,
        BoxGeometry geometry,
        LayoutUnit floatLeftSize,
        LayoutUnit floatRightSize)
    {
        if (Kind is LayoutBoxKind.Flex)
        {
            return new FlexLayoutAlgorithm(this, space, geometry).ComputeMinMaxSizes();
        }

        if (Kind is LayoutBoxKind.Grid)
        {
            return new GridLayoutAlgorithm(this, space, geometry, Containment.HasFlag(Containment.InlineSize)).ComputeMinMaxSizes();
        }

        return ColumnContent is null
            ? new BlockLayoutAlgorithm(this, space, geometry).ComputeMinMaxSizes(floatLeftSize, floatRightSize)
            : new ColumnLayoutAlgorithm(this, space, geometry).ComputeMinMaxSizes();
    }

    // The limits of a grid decide how many columns "repeat(auto-fill, …)" creates, and those of a
    // flexbox where a column ends. So the content can have another width each time.
    protected override bool CanCacheSizes()
    {
        if (!base.CanCacheSizes())
        {
            return false;
        }

        var hasVariableHeight = Style.LogicalMinHeight.HasPercentageOrStretch || Style.LogicalMaxHeight.HasPercentageOrStretch;
        var hasVariableWidth = Style.LogicalMinWidth.HasPercentageOrStretch || Style.LogicalMaxWidth.HasPercentageOrStretch;
        if (Kind is LayoutBoxKind.Flex)
        {
            return !hasVariableHeight || new FlexStyle(Style) is not { IsColumn: true, HasSeveralLines: true };
        }

        return Kind is not LayoutBoxKind.Grid
            || (!hasVariableWidth && (Style.LogicalAspectRatio is null || !hasVariableHeight));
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
            || IsFormulaPart
            || IsDocumentElement
            || IsSemiReplaced
            || Parent is null or LayoutReplaced
            || Parent.Style.Text.WritingMode != Style.Text.WritingMode
            || display.Inside is CssValueKeyword.FlowRoot
            || !BoxAlignment.Create(Style.Flex.AlignContent).IsNormal
            || Style.HasLineClamp
            || IsIsolated
            || ContainmentRules.IsSizeContainer(Style)
            || Style.HasColumns
            || Style.Column.ColumnSpan is CssValueKeyword.All
            || IsColumnContent;
    }

    // Ruby text, formulas and form fields cannot have columns, except for buttons. In a "fieldset"
    // element, the box around the content has them.
    private bool CanHaveColumns()
    {
        return Style.HasColumns
            && Kind is not LayoutBoxKind.Flex and not LayoutBoxKind.Grid and not LayoutBoxKind.ListMarker
            && this is not LayoutFieldset
            && !IsSvgText
            && Style.Box.Display.Inside is not CssValueKeyword.Ruby and not CssValueKeyword.Math
            && (!IsSemiReplaced || Source is ButtonElement);
    }

    private void AddToColumns(LayoutNode child)
    {
        if (child is not LayoutListMarker)
        {
            ColumnContent!.Add(child);
            return;
        }

        child.Parent = this;
        Children.Insert(0, child);
    }

    private void AddItem(LayoutNode child)
    {
        HasInlineChildren = false;
        if (!child.IsInlineLevel && !NeedsTable(child))
        {
            Append(child);
            return;
        }

        // Text in a flexbox is an item of its own. In an old flexbox, parts of a table also belong
        // to it.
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
