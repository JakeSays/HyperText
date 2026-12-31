// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css.Properties;
using HyperText.Layout.Floats;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Geometry;
using HyperText.Layout.Grids;
using HyperText.Layout.Tables;
using HyperText.Layout.Text;

namespace HyperText.Layout.Constraints;

// Everything outside of a box that its layout depends on: the space for it, the meaning of
// percentages, and the floating boxes around it. The builder sets the properties. After that, the
// object never changes, because it is also the key of the cache.
internal sealed class ConstraintSpace
{
    private LayoutUnit? _replacedChildPercentageBlockSize;

    // The direction of the box itself, not that of its container.
    public CssWritingDirection Direction { get; }

    public LogicalSize AvailableSize { get; set; }

    // The sizes that percentages relate to
    public LogicalSize PercentageSize { get; set; }

    // Whether the lines of the box run across those of its container.
    public bool IsOrthogonalRoot { get; set; }

    // Whether margins and floating boxes outside do not affect the content of the box, and the
    // reverse.
    public bool IsNewFormattingContext { get; set; }

    // Whether the available size is the size of the box, whatever its style says.
    public bool IsFixedInlineSize { get; set; }

    public bool IsFixedBlockSize { get; set; }

    // Whether percentages in the content do not work although the height is fixed.
    public bool IsInitialBlockSizeIndefinite { get; set; }

    public AutoSizeBehavior InlineAutoBehavior { get; set; }

    public AutoSizeBehavior BlockAutoBehavior { get; set; }

    // Whether the box does not have a style of its own, and therefore lacks margins, borders and
    // paddings.
    public bool IsAnonymous { get; set; }

    // Whether the result only serves to find a size. The cache keeps such results apart from the
    // final one.
    public bool IsMeasuring { get; set; }

    // Whether the container needs the size of the box before its own layout. This is not the case
    // if something around the container needs it.
    public bool IsOwnMeasurement { get; set; }

    // Whether the baseline of the box is that of an "inline-block".
    public bool UsesInlineBlockBaseline { get; set; }

    // The sides where a box that fills its container does not leave room for its margins.
    public LogicalSides IgnoredMarginsForStretch { get; set; }

    // Whether the box cannot be smaller than its content, even if its size is fixed.
    public bool EncompassesIntrinsicSize { get; set; }

    // The position of the box in its formatting context, before its own margin.
    public FlowOffset FlowOffset { get; set; }

    // The margins before the box that collapse with its own margin.
    public MarginStrut MarginStrut { get; set; }

    // The floating boxes that precede the box
    public ExclusionSpace ExclusionSpace { get; set; } = ExclusionSpace.Empty;

    // The box cannot start above this position, because it has the property "clear".
    public LayoutUnit ClearanceOffset { get; set; } = LayoutUnit.Minimum;

    // The final position, after an earlier layout found it.
    public LayoutUnit? ForcedBlockOffset { get; set; }

    // A guess for the final position from the last layout, which often saves a repetition.
    public LayoutUnit? OptimisticBlockOffset { get; set; }

    public AdjoiningObjects AdjoiningObjects { get; set; }

    public bool IsPushedByFloats { get; set; }

    public bool HasAncestorClearancePastFloats { get; set; }

    public TableCellConstraints? TableCell { get; set; }

    // Whether the box is directly in a table cell. Percentages have a special meaning there.
    public bool IsTableCellChild { get; set; }

    // Whether the box is a scroll container in a cell whose table has a limited height.
    public bool IsRestrictedTableCellChild { get; set; }

    // The plan of the table, for a section or a row. The other property is null then.
    public TableConstraints? TableOfSection { get; set; }

    public TableConstraints? TableOfRow { get; set; }

    // The number of the section or row in the table
    public int TableIndex { get; set; }

    // The finished tracks of a subgrid, or null for every other box
    public GridSubtree? GridSubtree { get; set; }

    // The page that the box is on, or null if the box cannot break. This is always the case on the
    // screen.
    public FragmentainerSpace? Fragmentainer { get; set; }

    // Whether the box could break, but must not do so because it hides everything below its end.
    public bool IsFragmentationDisabled { get; private set; }

    // The edges of the paper beside the box, or null for everything in the document
    public PaperEdges? PaperEdges { get; set; }

    // The number of lines that are still within the limit of "-webkit-line-clamp", or null for a
    // box outside of such a block. See LineClampState.
    public int? RemainingLines { get; set; }

    // The space above and below the letters that the box, or a line, has to remove. See
    // TextBoxTrimState.
    public TextBoxTrims TextBoxTrims { get; set; }

    // Whether the margins at the end of the box must not leave it, because the end of an ancestor
    // with the property "margin-trim" is there.
    public bool TrimsEndMargins { get; set; }

    // The free space above the box, or above a line, that annotations can use. For a line, a
    // negative number is the height of the annotations below the line before that are already in
    // the way.
    public LayoutUnit AnnotationSpace { get; set; }

    // Whether annotations in the box can use its margins and the free space beside its neighbors.
    // As in Chrome, all boxes inherit this from their containers. It is false while a table cell
    // gets measured, and in absolute boxes whose height depends on their content.
    public bool SharesAnnotationSpace { get; set; }

    // How far the neighbors of an operator in a formula are above and below the baseline, if the
    // operator grows with them, or null
    public LineMetrics? StretchedHeight { get; set; }

    // The same for the width of the parts above and below the operator
    public LayoutUnit? StretchedWidth { get; set; }

    // The height that percentages of images relate to. It differs from the usual one in table
    // cells.
    public LayoutUnit ReplacedChildPercentageBlockSize
    {
        get => _replacedChildPercentageBlockSize ?? PercentageSize.Block;
        set => _replacedChildPercentageBlockSize = value;
    }

    public LogicalSize ReplacedChildPercentageSize => new(PercentageSize.Inline, ReplacedChildPercentageBlockSize);

    // Percentages of all margins and paddings relate to the width of the container.
    public LayoutUnit MarginPercentageBase
    {
        get
        {
            var size = IsOrthogonalRoot
                ? PercentageSize.Block
                : PercentageSize.Inline;
            return size.ClampIndefiniteToZero();
        }
    }

    public bool IsTableCell => TableCell is not null;

    public bool HasClearanceOffset => ClearanceOffset != LayoutUnit.Minimum;

    public bool HasFloats => !ExclusionSpace.IsEmpty;

    public bool IsInlineStretched => InlineAutoBehavior is not AutoSizeBehavior.FitContent;

    public bool IsBlockStretched => BlockAutoBehavior is not AutoSizeBehavior.FitContent;

    // Whether the first guess for the position leaves out the margins, as in Chromium. With them,
    // it is right more often, which saves time on the screen. On a page, however, the result can
    // depend on the guess: a floating box that fits there can stay on the page.
    public bool ExpectsNoMargins { get; set; }

    // Whether earlier results do not count because their guess was wrong. Chromium knows most
    // positions from the layout for the screen, so its first guess for a page would have been
    // right.
    public bool IgnoresWrongGuesses { get; set; }

    // The position for floating boxes while the position of the box is not known.
    public LayoutUnit ExpectedBlockOffset
    {
        get
        {
            var margin = ExpectsNoMargins
                ? LayoutUnit.Zero
                : MarginStrut.Sum;
            return ForcedBlockOffset ?? OptimisticBlockOffset ?? (FlowOffset.Block + margin);
        }
    }

    public ConstraintSpace(CssWritingDirection direction)
    {
        Direction = direction;
    }

    public ConstraintSpace Clone()
    {
        return (ConstraintSpace)MemberwiseClone();
    }

    public ConstraintSpace CloneWithoutFragmentation()
    {
        var space = Clone();
        space.Fragmentainer = null;
        space.IsFragmentationDisabled = true;
        return space;
    }

    public bool HasSameInlineRules(ConstraintSpace other)
    {
        return IsFixedInlineSize == other.IsFixedInlineSize && InlineAutoBehavior == other.InlineAutoBehavior;
    }

    public bool HasSameBlockRules(ConstraintSpace other)
    {
        return IsFixedBlockSize == other.IsFixedBlockSize
            && IsInitialBlockSizeIndefinite == other.IsInitialBlockSizeIndefinite
            && BlockAutoBehavior == other.BlockAutoBehavior
            && IsTableCellChild == other.IsTableCellChild
            && IsRestrictedTableCellChild == other.IsRestrictedTableCellChild
            && EncompassesIntrinsicSize == other.EncompassesIntrinsicSize
            && TableCell?.AlignmentBaseline == other.TableCell?.AlignmentBaseline;
    }

    public bool HasSameSizes(ConstraintSpace other)
    {
        return AvailableSize == other.AvailableSize && PercentageSize == other.PercentageSize;
    }

    // Whether everything is equal that does not have a comparison of its own. Only then, a result
    // for the other space can be valid for this one.
    public bool HasSameContext(ConstraintSpace other)
    {
        return Direction == other.Direction
            && IsOrthogonalRoot == other.IsOrthogonalRoot
            && IsNewFormattingContext == other.IsNewFormattingContext
            && IsAnonymous == other.IsAnonymous
            && UsesInlineBlockBaseline == other.UsesInlineBlockBaseline
            && IgnoredMarginsForStretch == other.IgnoredMarginsForStretch
            && AdjoiningObjects == other.AdjoiningObjects
            && IsPushedByFloats == other.IsPushedByFloats
            && HasAncestorClearancePastFloats == other.HasAncestorClearancePastFloats
            && RemainingLines == other.RemainingLines
            && TextBoxTrims == other.TextBoxTrims
            && TrimsEndMargins == other.TrimsEndMargins
            && AnnotationSpace == other.AnnotationSpace
            && SharesAnnotationSpace == other.SharesAnnotationSpace
            && StretchedHeight == other.StretchedHeight
            && StretchedWidth == other.StretchedWidth
            && _replacedChildPercentageBlockSize == other._replacedChildPercentageBlockSize
            && Equals(GridSubtree, other.GridSubtree)
            && HasSamePage(other)
            && HasSameTable(other);
    }

    // The place on the page needs a comparison of its own, because it does not matter for a box
    // that fits.
    private bool HasSamePage(ConstraintSpace other)
    {
        if (IsFragmentationDisabled != other.IsFragmentationDisabled)
        {
            return false;
        }

        return Fragmentainer is null || other.Fragmentainer is null
            ? Fragmentainer == other.Fragmentainer
            : Fragmentainer.HasSameContext(other.Fragmentainer);
    }

    private bool HasSameTable(ConstraintSpace other)
    {
        if (TableCell is null != other.TableCell is null
            || TableOfRow is null != other.TableOfRow is null
            || TableOfSection is null != other.TableOfSection is null)
        {
            return false;
        }

        return (TableCell is null || TableCell.HasSameContext(other.TableCell!))
            && (TableOfRow is null || TableOfRow.HasSameRow(other.TableOfRow!, TableIndex, other.TableIndex))
            && (TableOfSection is null || TableOfSection.HasSameSection(other.TableOfSection!, TableIndex, other.TableIndex));
    }
}
