// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Layout.Absolute;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;

namespace HyperText.Layout.Tables;

// Lays out the part of a table that is on one page. A low header and a low footer appear again on
// every page.
internal sealed class TablePartLayout
{
    // Only a header or footer that is not higher than this part of the page appears again.
    private const int MaximumRepeatedPart = 4;

    private readonly LayoutTable _table;
    private readonly ConstraintSpace _space;
    private readonly BoxFragmentBuilder _builder;
    private readonly BreakBuilder _breaks;
    private readonly EarlyBreak? _earlyBreak;
    private readonly TableMeasurement _measurement;
    private readonly TableConstraints _plan;
    private readonly LogicalSize _spacing;
    private readonly BoxStrut _borderPadding;
    private readonly CssWritingDirection _direction;

    // What the previous page contains, or null on the first one
    private readonly TableContinuation? _previous;

    // The captions and sections in the order of the layout, and the number of the first section
    private readonly List<LayoutNode> _boxes = [];
    private readonly int _firstSection;

    // Whether an earlier layout found out that the border of the table ends on this page.
    private readonly bool _isKnownToEnd;

    // The height of the page at the start of the table
    private readonly LayoutUnit _spaceLeft;

    // The height that is still missing according to the style
    private readonly LayoutUnit _minimumGridSize;
    private readonly LayoutUnit _spacingBeforeFirst;

    private ChildIterator _children;

    // The current place
    private LayoutUnit _offset;

    // The table between its captions, or null as long as it has not started
    private LayoutUnit? _gridStart;
    private LayoutUnit _gridEnd;

    // How much the style makes the table higher than its content
    private LayoutUnit _inflation;
    private LayoutUnit _spacingAfterLast;
    private LayoutUnit _headerSize;
    private LayoutUnit _footerSize;
    private bool _hasRepeatedHeader;
    private bool _hasPendingFooter;
    private bool _hasStartEdge = true;
    private bool _hasEndEdge = true;

    // Whether something that does not repeat is on the page, so the page can end after it.
    private bool _hasSeparation;

    // Whether a section that does not repeat has started here, or hangs over from the page before.
    private bool _hasEnteredBody;
    private bool _hasBroken;
    private bool _hasEndedGrid;
    private bool _isPastGrid;

    // Whether the layout has to run again, because only its end showed that the border of the table
    // ends on this page.
    public bool NeedsLayoutAsLast { get; private set; }

    private bool IsPaged => _space.Fragmentainer is not null;

    // Whether the end of the page is known. This is not the case while columns around the table
    // find their height.
    private bool HasPageEnd => _space.Fragmentainer is { HasKnownSize: true };

    public TablePartLayout(
        LayoutTable table,
        BoxFragmentBuilder builder,
        EarlyBreak? earlyBreak,
        TableMeasurement measurement,
        TableConstraints plan,
        LayoutUnit minimumGridSize,
        bool isKnownToEnd)
    {
        _table = table;
        _space = builder.Space;
        _builder = builder;
        _breaks = builder.Breaks!;
        _earlyBreak = earlyBreak;
        _measurement = measurement;
        _plan = plan;
        _spacing = plan.BorderSpacing;
        _borderPadding = builder.BorderPadding;
        _direction = plan.Direction;
        _previous = _breaks.PreviousToken?.Data as TableContinuation;
        _isKnownToEnd = isKnownToEnd;
        _minimumGridSize = minimumGridSize;
        _spacingBeforeFirst = _spacing.Block;
        AddCaptions(CssValueKeyword.Top);
        _firstSection = _boxes.Count;
        _boxes.AddRange(table.Grid.Sections);
        AddCaptions(CssValueKeyword.Bottom);
        _children = CreateIterator();
        if (isKnownToEnd)
        {
            // The border at the end stays together with the content, even if it hangs over the end
            // of the page.
            _breaks.ClonesEndEdge = false;
            _breaks.KeepsEndEdge = true;
        }

        _spaceLeft = BoxBreaks.GetSpaceLeft(builder, true);
        if (_previous is null)
        {
            return;
        }

        _minimumGridSize -= _previous.ConsumedGridSize;
        _isPastGrid = _previous.IsPastGrid;
        if (_previous.HasEnteredGrid)
        {
            _hasStartEdge = table.Style.Border.BoxDecorationBreak is CssValueKeyword.Clone && !_isPastGrid;
            _spacingBeforeFirst = LayoutUnit.Zero;
        }

        _hasEndEdge = !_isPastGrid;
    }

    public LayoutResult Layout()
    {
        _builder.LineOffset = _space.FlowOffset.Line;
        _builder.BlockOffset = _space.FlowOffset.Block;
        FindRepeatedSections();
        _hasEnteredBody = _breaks.PreviousToken is { MonolithicOverflow.IsZero: false };
        if (!LayoutChildren())
        {
            return _builder.Abort(LayoutStatus.NeedsEarlierBreak);
        }

        if (_gridStart is null && !_isPastGrid && !_hasBroken)
        {
            StartGrid();
        }

        var continues = _gridStart is not null && !_isPastGrid && _hasBroken;
        if (_hasPendingFooter && _gridStart is not null)
        {
            AddFooter();
        }

        _breaks.HasSeenAllChildren = !_children.MoveNext();
        FinishGrid();
        SetBlockSize();
        var status = BoxBreaks.Finish(_builder);
        if (status is not BreakStatus.Continue)
        {
            return _builder.Abort(status);
        }

        // The captions are outside of the border, so the rules for other boxes do not apply.
        _breaks.HasStartEdge = _hasStartEdge;
        _breaks.HasEndEdge = _hasEndEdge;
        var hasEnteredGrid = _previous is { HasEnteredGrid: true } || _gridStart is not null;
        AddTableParts(hasEnteredGrid);
        OutOfFlowLayout.Run(_builder);
        NeedsLayoutAsLast = (_hasRepeatedHeader || _breaks.ClonesEndEdge) && hasEnteredGrid && !continues && !_isKnownToEnd;
        return _builder.Build();
    }

    private void AddCaptions(CssValueKeyword side)
    {
        foreach (var caption in _table.Grid.Captions)
        {
            if (caption.Style.List.CaptionSide == side)
            {
                _boxes.Add(caption);
            }
        }
    }

    private ChildIterator CreateIterator()
    {
        return new ChildIterator(_table, _boxes, _breaks.PreviousToken);
    }

    // Finds out which of the header and the footer are on every page. The footer needs its room
    // before the rows can use the page.
    private void FindRepeatedSections()
    {
        var header = _table.Grid.Header;
        var footer = _table.Grid.Footer;
        if (header is null && footer is null)
        {
            return;
        }

        var children = CreateIterator();
        while (children.MoveNext())
        {
            var isHeader = children.Current == header;
            if ((!isHeader && children.Current != footer) || children.Token is { IsBreakInside: true })
            {
                continue;
            }

            var blockSize = _measurement.Sections[_boxes.IndexOf(children.Current) - _firstSection].BlockSize;
            if (children.Token is not { IsRepeated: true } && !CanRepeat(children.Current, blockSize))
            {
                continue;
            }

            if (isHeader)
            {
                _hasRepeatedHeader = true;
                continue;
            }

            _hasPendingFooter = true;
            _footerSize = blockSize + _spacing.Block;
            if (_plan.HasCollapsedBorders)
            {
                _footerSize += _borderPadding.BlockEnd;
            }
        }
    }

    // Decides on the first page of the table. Afterward, it would be too late to start with the
    // repetition.
    private bool CanRepeat(LayoutNode section, LayoutUnit blockSize)
    {
        return _previous is not { HasEnteredGrid: true }
            && _space.Fragmentainer is { } page
            && blockSize <= page.BlockSize / MaximumRepeatedPart
            && BreakValues.IsAvoided(page, section.Style.Column.BreakInside);
    }

    // Returns false if the page ends at a bad place, and an earlier one is better.
    private bool LayoutChildren()
    {
        while (_children.MoveNext())
        {
            if (_children.Current is not LayoutBox { IsAbsolute: false } child)
            {
                continue;
            }

            if (_earlyBreak is not null && _earlyBreak.IsBefore(child))
            {
                ChildBreaks.AddBreakBefore(child, _builder, BreakAppeal.Perfect, false);
                _hasPendingFooter &= child != _table.Grid.Footer;
                _hasBroken = true;
                return true;
            }

            var status = child is LayoutTableSection section
                ? AddSection(section, _children.Token)
                : AddCaption(child, _children.Token);
            if (status is not BreakStatus.Continue)
            {
                _hasBroken = true;
                return status is BreakStatus.BrokeBefore;
            }

            if (_breaks.HasInflowBreakInside)
            {
                _hasBroken = true;
                return true;
            }
        }

        return true;
    }

    private BreakStatus AddCaption(LayoutBox caption, BlockBreakToken? token)
    {
        var isBottom = caption.Style.List.CaptionSide is CssValueKeyword.Bottom;
        if (isBottom && !_isPastGrid)
        {
            if (_gridStart is null)
            {
                StartGrid();
            }

            EndGrid();
            _isPastGrid = !HasPageEnd || _gridEnd <= _spaceLeft;
        }

        var inlineSize = _builder.Size.Inline;
        var margins = BreakMargins.Adjust(BoxEdges.ComputeMargins(caption.Style, inlineSize, _direction), token);
        var space = TableSpaces.CreateForCaption(_table, caption, inlineSize, _space.IsMeasuring);
        space.SharesAnnotationSpace = _space.SharesAnnotationSpace;
        if (IsPaged && !caption.IsMonolithic)
        {
            space.Fragmentainer = _space.Fragmentainer!.MoveTo(caption, _offset + margins.BlockStart);
        }

        var result = caption.Layout(space, new BreakInput(token, _earlyBreak?.FindInside(caption)));
        var size = result.Fragment.GetSize(_direction);
        margins = BoxEdges.ResolveAutoMargins(margins, caption.Style, _table.Style, inlineSize, size.Inline);
        _headerSize = LayoutUnit.Zero;
        if (IsPaged)
        {
            var status = BreakBeforeIfNecessary(caption, result, _offset + margins.BlockStart);
            if (status is not BreakStatus.Continue)
            {
                return status;
            }
        }

        _offset += margins.BlockStart;
        _builder.AddResult(result, new LogicalOffset(margins.InlineStart, _offset));
        _offset += size.Block + margins.BlockEnd;
        _isPastGrid |= isBottom;
        _hasSeparation = true;
        return BreakStatus.Continue;
    }

    private BreakStatus AddSection(LayoutTableSection section, BlockBreakToken? token)
    {
        // The table starts with its first section, but only if this stays on the page.
        var gridStart = _gridStart ?? _offset;
        var spacing = _spacing.Block;
        if (_gridStart is null)
        {
            _offset += GetStartEdge();
            spacing = _spacingBeforeFirst;
        }

        var isHeader = section == _table.Grid.Header;
        var isFooter = section == _table.Grid.Footer;
        var isRepeated = (isHeader && _hasRepeatedHeader) || (isFooter && _hasPendingFooter);
        var appearsAgain = isRepeated && !_isKnownToEnd && _hasRepeatedHeader;
        var offsetWithoutRows = _offset;
        var offsetBeforeHeader = _offset;
        var isOverContent = false;
        if (isHeader && isRepeated)
        {
            if (_breaks.PreviousToken is { MonolithicOverflow: { IsZero: false } overflow })
            {
                // Content that cannot break still covers this page. The header is at the start of
                // the page nevertheless.
                _offset = -overflow;
                isOverContent = true;
            }

            if (_plan.HasCollapsedBorders && !_hasStartEdge)
            {
                // On the first page, the header shares this border with the table.
                _offset += _borderPadding.BlockStart;
            }
        }

        if (isFooter)
        {
            _hasPendingFooter = false;
        }

        _offset += spacing;
        var space = CreateSectionSpace(section, _offset - _headerSize, isRepeated);
        var previousToken = token is { IsRepeated: true }
            ? null
            : token;
        var result = section.Layout(space, new BreakInput(previousToken, _earlyBreak?.FindInside(section)));
        _spacingAfterLast = token is { IsAtBlockEnd: true }
            ? LayoutUnit.Zero
            : _spacing.Block;
        if (!result.Box.HasContent)
        {
            // An empty section does not have a distance to its neighbors.
            _spacingAfterLast = _spacing.Block;
            _offset = offsetWithoutRows;
        }

        if (IsPaged && (token is null || !isRepeated))
        {
            var status = BreakBeforeIfNecessary(section, result, _offset - _headerSize);
            if (status is not BreakStatus.Continue)
            {
                return status;
            }
        }

        AddSectionResult(section, result, token, isRepeated, appearsAgain);
        if (isHeader && isRepeated)
        {
            _headerSize = _offset - offsetBeforeHeader + _spacing.Block;
            if (isOverContent)
            {
                _offset = LayoutUnit.Max(_offset, offsetBeforeHeader);
            }
        }

        _gridStart = gridStart;
        _gridEnd = _offset;
        _hasEnteredBody |= !isRepeated;
        _hasSeparation |= !isRepeated;
        return BreakStatus.Continue;
    }

    private void AddSectionResult(
        LayoutTableSection section,
        LayoutResult result,
        BlockBreakToken? token,
        bool isRepeated,
        bool appearsAgain)
    {
        var box = result.Box;
        if (box.FirstBaseline is { } first)
        {
            _builder.FirstBaseline ??= _offset + first;
        }

        if (box.LastBaseline is { } last)
        {
            _builder.LastBaseline = _offset + last;
        }

        var candidateCount = _builder.HasOutOfFlowCandidates
            ? _builder.OutOfFlowCandidates.Count
            : 0;
        _builder.AddResult(result, new LogicalOffset(_borderPadding.InlineStart + _spacing.Inline, _offset));
        _offset += box.GetSize(_direction).Block;
        if (!isRepeated)
        {
            return;
        }

        if (token is { IsRepeated: true })
        {
            // Absolute boxes that relate to an ancestor of the section are only on the first page.
            _builder.OutOfFlowCandidates.RemoveRange(candidateCount, _builder.OutOfFlowCandidates.Count - candidateCount);
        }

        if (appearsAgain)
        {
            _breaks.ChildTokens.Add(BlockBreakToken.CreateRepeated(section, token?.NextFragmentIndex ?? 0));
        }
    }

    // The offset does not contain a repeated header, as if the page started after it.
    private ConstraintSpace CreateSectionSpace(LayoutTableSection section, LayoutUnit offset, bool isRepeated)
    {
        var index = _boxes.IndexOf(section) - _firstSection;
        var space = TableSpaces.CreateForSection(_builder, _plan, index, _measurement.Sections[index].BlockSize);
        if (IsPaged && !isRepeated)
        {
            space.Fragmentainer = ChildBreaks.CreateSpace(_builder, section, offset)?.Reserve(_headerSize + _footerSize);
        }

        return space;
    }

    private BreakStatus BreakBeforeIfNecessary(LayoutBox child, LayoutResult result, LayoutUnit offset)
    {
        return ChildBreaks.BreakBeforeIfNecessary(child, result, _builder, BoxBreaks.GetOffset(_builder, true) + offset, _hasSeparation);
    }

    // The page ends before the footer, which is at the end of each page. The sections before it
    // have to start on the next page.
    private void AddFooter()
    {
        var footer = _table.Grid.Footer!;
        while (_children.MoveNext() && _children.Current != footer)
        {
            _breaks.ChildTokens.Add(BlockBreakToken.CreateBreakBefore((LayoutBox)_children.Current, false));
        }

        if (_children.Current != footer)
        {
            throw new InvalidOperationException("The footer of the table has to follow after the last child of the page.");
        }

        // Content that cannot break can cover the end of the page. The footer is there
        // nevertheless.
        var token = _children.Token;
        var offset = _offset;
        var pageOffset = BoxBreaks.GetOffset(_builder, true);
        var capacity = BoxBreaks.GetCapacity(_builder, true);
        if (_hasEnteredBody && HasPageEnd)
        {
            _offset = LayoutUnit.Min(_offset, capacity - _space.Fragmentainer!.Offset - _footerSize);
        }

        var result = footer.Layout(CreateSectionSpace(footer, _offset, true));
        var isFirst = token is null or { IsBreakBefore: true };
        if (isFirst && !ChildBreaks.MovePast(result, _space.Fragmentainer!, _direction, capacity, pageOffset + _offset, BreakAppeal.LastResort))
        {
            ChildBreaks.BreakBefore(footer, result, _builder, pageOffset + _offset, BreakAppeal.LastResort, false);
        }
        else
        {
            AddSectionResult(footer, result, token, true, true);
        }

        _offset = offset;
    }

    private LayoutUnit GetStartEdge()
    {
        return _hasStartEdge
            ? _borderPadding.BlockStart
            : LayoutUnit.Zero;
    }

    private void StartGrid()
    {
        _gridStart = _offset;
        _gridEnd = _offset + GetStartEdge();
    }

    private void EndGrid()
    {
        var size = _gridEnd + _spacingAfterLast + _borderPadding.BlockEnd - _gridStart!.Value;
        var gridSize = LayoutUnit.Max(size, _minimumGridSize);
        _gridEnd = _gridStart.Value + gridSize;
        _inflation = gridSize - size;
        _offset = _gridEnd;
        _hasEndedGrid = true;
    }

    private void FinishGrid()
    {
        if (_gridStart is not null && !_isPastGrid)
        {
            if (_hasBroken)
            {
                if (HasPageEnd)
                {
                    _gridEnd = LayoutUnit.Max(_gridEnd, _spaceLeft);
                }

                _spacingAfterLast = LayoutUnit.Zero;
            }
            else if (HasPageEnd)
            {
                // The distance after the last row ends at the end of the page.
                var spacing = LayoutUnit.Min(_spacingAfterLast, _spaceLeft - _offset - _borderPadding.BlockEnd).ClampNegativeToZero();
                _breaks.IsTruncated |= spacing != _spacingAfterLast;
                _spacingAfterLast = spacing;
            }

            if (!_hasEndedGrid)
            {
                EndGrid();
                _isPastGrid = !_hasBroken && (!HasPageEnd || _gridEnd <= _spaceLeft);
            }
        }

        _hasStartEdge &= _gridStart is not null;
        _hasEndEdge &= _isPastGrid || (_breaks.ClonesEndEdge && _gridStart is not null);
    }

    private void SetBlockSize()
    {
        var blockSize = _offset.ClampNegativeToZero();
        var intrinsicSize = blockSize - _inflation;
        if (!_hasEndedGrid && !_isPastGrid)
        {
            // The border at the end always counts here. The calculation of the break decides
            // whether it is on this page.
            var endSize = _borderPadding.BlockEnd + _spacingAfterLast;
            intrinsicSize += endSize;
            blockSize += endSize;
        }

        var consumedSize = _breaks.PreviousToken?.ConsumedBlockSize ?? LayoutUnit.Zero;
        blockSize += consumedSize;
        if (_space.IsFixedBlockSize)
        {
            blockSize = _space.EncompassesIntrinsicSize
                ? LayoutUnit.Max(_space.AvailableSize.Block, consumedSize + intrinsicSize)
                : _space.AvailableSize.Block;
        }

        _builder.IntrinsicBlockSize = intrinsicSize;
        _builder.Size = new LogicalSize(_builder.Size.Inline, blockSize);
    }

    private void AddTableParts(bool hasEnteredGrid)
    {
        var gridRect = default(LogicalRect);
        if (_gridStart is { } start)
        {
            var end = LayoutUnit.Min(_gridEnd, _builder.Size.Block);
            gridRect = new LogicalRect(new LogicalOffset(LayoutUnit.Zero, start), new LogicalSize(_builder.Size.Inline, end - start));
        }

        _builder.Table = new TableParts(_table, gridRect, _plan.Columns);
        _builder.TableColumnCount = _plan.Columns.Length;
        var consumedGridSize = (_previous?.ConsumedGridSize ?? LayoutUnit.Zero) + gridRect.Size.Block;
        _breaks.Data = new TableContinuation(_measurement, _plan, consumedGridSize, hasEnteredGrid, _isPastGrid);
    }
}
