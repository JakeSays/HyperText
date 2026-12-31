// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.CompilerServices;
using HyperText.Css.Properties;
using HyperText.Layout.Anchors;
using HyperText.Layout.Boxes;
using HyperText.Layout.Columns;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Absolute;

// Lays out the absolute boxes on several pages or columns after everything else. The size of their
// containers is only known then, and a box can even start on an earlier page than its place in the
// document. Each fragment of a box becomes a child of its container on the same page. If the
// container ends before this page, the fragment hangs over from an earlier one.
internal abstract class AbsoluteBoxPaginator
{
    private readonly List<Page> _pages = [];

    // The places of all boxes that can contain absolute ones or change their shape, in the order of
    // the pages
    private readonly Dictionary<LayoutBox, List<BoxPlace>> _containers = [];

    // Empty parts of these boxes on pages after their end
    private readonly Dictionary<LayoutBox, List<BoxPlace>> _emptyParts = [];
    private readonly Queue<PostponedBox> _boxes = [];

    // The boxes whose container does not have its final height yet
    private readonly List<PostponedBox> _waitingBoxes = [];

    // The columns inside of the pages that do not have their absolute boxes yet
    private readonly List<NestedColumns> _nestedColumns = [];

    protected LayoutTree Tree { get; }

    protected CssWritingDirection Direction { get; }

    protected int PageCount => _pages.Count;

    protected abstract FragmentainerKind Kind { get; }

    // Whether the boxes only show how high the columns have to be, so that nothing must change.
    protected virtual bool IsMeasuring => false;

    protected AbsoluteBoxPaginator(LayoutTree tree, CssWritingDirection direction)
    {
        Tree = tree;
        Direction = direction;
    }

    public void AddPage(BoxFragment content, bool hasOwnBoxes = true)
    {
        var start = _pages.Count == 0
            ? LayoutUnit.Zero
            : _pages[^1].Start + _pages[^1].BlockSize;
        var blockSize = LayoutUnit.Max(content.GetSize(Direction).Block, LayoutUnit.FromPixels(1));
        _pages.Add(new Page(content, start, blockSize));
        if (hasOwnBoxes)
        {
            Collect(new BoxPlace(content, _pages.Count - 1, default, default), null);
        }
    }

    // Lays out all boxes. If more pages follow, those whose container continues there have to wait.
    public void Run(bool isComplete = true)
    {
        LayoutNestedColumns();
        if (Tree.HasAnchors)
        {
            SortBoxes();
        }

        while (_boxes.TryDequeue(out var box))
        {
            Tree.CheckCancellation();
            if (!isComplete && _containers[box.Container][^1].Fragment.Part!.Token is not null)
            {
                _waitingBoxes.Add(box);
                continue;
            }

            LayoutBox(box);
            LayoutNestedColumns();
        }

        foreach (var box in _waitingBoxes)
        {
            _boxes.Enqueue(box);
        }

        _waitingBoxes.Clear();
    }

    // The offset of a fragment in another one on the screen, as if both were in the same box
    public virtual PhysicalOffset GetDistance(BoxPlace parent, BoxPlace place)
    {
        return GetFlowDistance(parent, place);
    }

    // The same as if all columns were below each other
    private PhysicalOffset GetFlowDistance(BoxPlace parent, BoxPlace place)
    {
        var page = _pages[place.Page];
        var parentPage = _pages[parent.Page];
        var pageRect = new LogicalRect(new LogicalOffset(LayoutUnit.Zero, page.Start - parentPage.Start), Direction.ToLogical(page.Content.Size));
        return place.Offset + Direction.ToPhysical(pageRect, parentPage.Content.Size).Offset - parent.Offset;
    }

    // Finds the container of a box that relates to an ancestor of the box around it. The place is
    // that of the latter.
    public void AddBoxInside(OutOfFlowBox box, BoxPlace place)
    {
        box = box.FindContainer();
        var ancestor = FindContainer(box);
        if (!_containers.ContainsKey(ancestor))
        {
            AddRemainingBox(box, place);
            return;
        }

        var parent = FindParent(ancestor, place.Page);
        var direction = parent.Fragment.Style.Direction;
        var rect = new PhysicalRect(GetFlowDistance(parent, place), place.Fragment.Size);
        var offset = direction.ToLogical(rect, parent.Fragment.Size).Offset;
        box = box.Convert(direction, place.Fragment.Size);
        if (box.InlineContainer is not null)
        {
            // The distance contains the offset of the inline element, but its own one is separate.
            offset -= box.InlineContainerOffset;
        }

        _boxes.Enqueue(new PostponedBox(box.Propagate(offset, default), parent, null));
    }

    // Passes the anchors in a new box to everything around it, because their layout is already
    // finished. The places relate to the box. If they are null, these are the anchors in the
    // fragment, and the box itself if it is one.
    public void AddAnchors(BoxPlace place, ImmutableArray<AnchorPlace>? anchors)
    {
        var current = place;
        for (var box = FindContainer((LayoutBox)place.Fragment.Node); !IsPage(box); box = FindContainer(box))
        {
            if (_containers.ContainsKey(box))
            {
                var ancestor = FindParent(box, current.Page);
                anchors = Collect(current, anchors, box, ancestor.Fragment.Size, GetFlowDistance(ancestor, current));
                ancestor.Fragment.AddAnchors(anchors.Value);
                current = ancestor;
            }
        }

        var page = _pages[place.Page].Content;
        var content = new BoxPlace(page, place.Page, default, default);
        var pageAnchors = Collect(current, anchors, page.Node, page.Size, GetFlowDistance(content, current));
        page.AddAnchors(pageAnchors);
        AddAnchorsOutside(content, pageAnchors);

        static ImmutableArray<AnchorPlace> Collect(
            BoxPlace place,
            ImmutableArray<AnchorPlace>? anchors,
            LayoutNode container,
            PhysicalSize size,
            PhysicalOffset offset)
        {
            var collector = new AnchorCollector(container, size);
            if (anchors is null)
            {
                collector.Add(place.Fragment, offset);
            }
            else
            {
                collector.AddContent(place.Fragment, anchors.Value, offset);
            }

            return collector.Finish();
        }
    }

    // Does the same for everything around the pages or columns. The places relate to the page or
    // column.
    protected virtual void AddAnchorsOutside(BoxPlace content, ImmutableArray<AnchorPlace> anchors)
    {
    }

    // Creates another page at the end, and adds it with "AddPage". Returns false if this would be
    // too many.
    protected abstract bool CreatePage();

    // Keeps a box that relates to something outside of the pages.
    protected abstract void AddRemainingBox(OutOfFlowBox box, BoxPlace place);

    // Finds out whether something in the box did not fit.
    protected virtual void Measure(LayoutResult result, LayoutUnit blockSize, LayoutUnit offset)
    {
    }

    // Lays out a box that relates to the document itself, and not to one of its elements. This is
    // only possible on paper.
    protected virtual void LayoutBoxOfDocument(OutOfFlowBox box, int page, LayoutUnit? clipOffset)
    {
        throw new InvalidOperationException("Only pages contain boxes that relate to the document.");
    }

    protected BoxFragment GetPageContent(int page)
    {
        return _pages[page].Content;
    }

    protected LayoutUnit GetPageStart(int page)
    {
        return _pages[page].Start;
    }

    protected LayoutUnit GetPageSize(int page)
    {
        return _pages[page].BlockSize;
    }

    // Finds the page that a box starts on, and the offset there. Returns false if there would be
    // too many pages. A container that cuts off its content only shows the box if this starts on
    // the same page or later.
    protected bool FindPage(ref LogicalOffset offset, LayoutUnit blockSize, LayoutUnit? clipOffset, out int page)
    {
        page = FindPage(offset.Block, blockSize, clipOffset);
        if (!CreatePages(page))
        {
            return false;
        }

        offset.Block -= _pages[page].Start;
        return true;
    }

    // Creates pages until the one with this index exists. Returns false if there are too many.
    protected bool CreatePages(int index)
    {
        while (index >= _pages.Count)
        {
            if (!CreatePage())
            {
                return false;
            }
        }

        return true;
    }

    protected PhysicalOffset ToPhysical(LogicalOffset offset, BoxFragment fragment, int page)
    {
        return Direction.ToPhysical(new LogicalRect(offset, fragment.GetSize(Direction)), _pages[page].Content.Size).Offset;
    }

    // Lays out the box on this page, and then on the next ones as long as something of it is left.
    // The relative offset is that of the container, which moves all parts afterward.
    protected void LayoutParts(
        LayoutBox container,
        LayoutBox box,
        AbsoluteBoxLayout layout,
        int page,
        LogicalOffset offset,
        LayoutUnit? clipOffset,
        PhysicalOffset relativeOffset = default)
    {
        BlockBreakToken? token = null;
        while (CreatePages(page))
        {
            var blockSize = _pages[page].BlockSize;
            var space = layout.CreateSpace();
            if (!box.IsMonolithic)
            {
                var pageName = Kind is FragmentainerKind.Page
                    ? BreakValues.FindPageName(box.Style)
                    : null;
                space.Fragmentainer = new FragmentainerSpace(Kind, blockSize, offset.Block, pageName, layout.Traits);
                if (clipOffset is not null && page == _pages.Count - 1)
                {
                    // What the container cuts off does not need another page.
                    space = space.CloneWithoutFragmentation();
                }
            }

            var result = box.Layout(space, new BreakInput(token));
            var fragment = result.Box;
            if (IsMeasuring)
            {
                Measure(result, blockSize, offset.Block);
            }
            else
            {
                Attach(container, new BoxPlace(fragment, page, ToPhysical(offset, fragment, page) + relativeOffset, relativeOffset), clipOffset);
            }

            token = fragment.Part?.Token;
            if (token is null)
            {
                if (clipOffset is null && Kind is FragmentainerKind.Page)
                {
                    // The movement does not have an influence on breaks, but the user still has to
                    // see the end of the box.
                    var movement = Direction.ToLogical(relativeOffset, default, default).Block;
                    CreatePagesForOverflow(fragment, page, offset.Block + movement);
                }

                return;
            }

            offset.Block = token.MonolithicOverflow;
            page++;
        }
    }

    // Boxes with the innermost containers are first, because they can be anchors for the others.
    // The rest has the order of the document.
    private void SortBoxes()
    {
        var boxes = _boxes.ToArray();
        _boxes.Clear();
        var sortedBoxes = boxes
            .OrderByDescending(static box => box.Box.InlineContainer?.CountAncestors() ?? box.Container.CountAncestors())
            .ThenBy(static box => box.Container.Tree.GetPlaceInOrder(box.Box.Box));
        foreach (var box in sortedBoxes)
        {
            _boxes.Enqueue(box);
        }
    }

    // Finds the absolute boxes in a fragment. The offset is that of the closest ancestor that cuts
    // off its content, or null.
    private void Collect(BoxPlace place, LayoutUnit? clipOffset)
    {
        // Boxes that cannot break already contain their absolute boxes.
        var fragment = place.Fragment;
        if (fragment.Part is null || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        if (fragment.Node is LayoutBox box)
        {
            if (box.HidesBlockOverflow && Kind is FragmentainerKind.Page)
            {
                clipOffset = GetFlowOffset(place).Block;
            }

            if (OutOfFlowLayout.CanBeContainer(box) || box.ShapesOverflow || HasInlineContainer(fragment))
            {
                AddPlace(_containers, box, place);
            }
        }

        foreach (var child in fragment.OriginalChildren)
        {
            var relativeOffset = place.RelativeOffset + RelativePositions.FindPhysicalOffset(child.Fragment, fragment);
            var childPlace = new BoxPlace(child.Fragment, place.Page, place.Offset + child.Offset, relativeOffset);
            if (child.Fragment.Node is LayoutBlock { IsColumnContent: true } content)
            {
                AddNestedColumn(content, place, childPlace);
            }
            else
            {
                Collect(childPlace, clipOffset);
            }
        }

        foreach (var item in fragment.OriginalLines)
        {
            if (item.Box is not { IsInlineBox: false } inner)
            {
                continue;
            }

            var relativeOffset = place.RelativeOffset + RelativePositions.FindPhysicalOffset(inner, fragment);
            if (inner.Node.Parent is LayoutInline inline)
            {
                var direction = fragment.Style.Direction;
                relativeOffset += direction.ToPhysical(RelativePositions.FindInlineOffset(inline, direction), default, default);
            }

            Collect(new BoxPlace(inner, place.Page, place.Offset + item.Rect.Offset, relativeOffset), clipOffset);
        }

        // Boxes that relate to something inside of this one are first, because they can be anchors
        // for the others.
        if (fragment.Node is LayoutBox)
        {
            foreach (var postponedBox in fragment.PostponedBoxes)
            {
                _boxes.Enqueue(new PostponedBox(postponedBox, place, clipOffset));
            }
        }
    }

    // Whether an absolute box can relate to an inline element in this fragment.
    private static bool HasInlineContainer(BoxFragment fragment)
    {
        if (!fragment.PostponedBoxes.IsEmpty)
        {
            return true;
        }

        foreach (var item in fragment.Lines)
        {
            if (item.Box is { IsInlineBox: true } && item.Node is LayoutInline { ContainsAbsoluteBoxes: true })
            {
                return true;
            }
        }

        return false;
    }

    private static void AddPlace(Dictionary<LayoutBox, List<BoxPlace>> boxes, LayoutBox box, BoxPlace place)
    {
        if (!boxes.TryGetValue(box, out var places))
        {
            places = [];
            boxes.Add(box, places);
        }

        places.Add(place);
    }

    private void AddNestedColumn(LayoutBlock content, BoxPlace parent, BoxPlace column)
    {
        var columns = _nestedColumns.Find(columns => columns.Content == content);
        if (columns is null)
        {
            columns = new NestedColumns(content);
            _nestedColumns.Add(columns);
        }

        columns.Add(parent, column);
    }

    // The boxes in nested columns that relate to something in these columns do not matter for the
    // pages.
    private void LayoutNestedColumns()
    {
        if (!IsMeasuring)
        {
            foreach (var columns in _nestedColumns)
            {
                new NestedColumnPaginator(this, columns).Run();
            }
        }

        _nestedColumns.Clear();
    }

    private void LayoutBox(PostponedBox postponedBox)
    {
        var place = postponedBox.Place;
        var container = postponedBox.Container;
        if (container == Tree.Root)
        {
            LayoutBoxOfDocument(postponedBox.Box, place.Page, postponedBox.ClipOffset);
            return;
        }

        var box = postponedBox.Box.Box;
        var candidate = postponedBox.Box.Move(new LogicalOffset(LayoutUnit.Zero, place.Fragment.Part!.PreviousBlockSize));
        var layout = AnchoredLayout.Create(new AbsoluteContainer(container, place.Fragment), candidate, true);
        var offset = FindFlowOffset(container, place, new LogicalRect(layout.Offset - candidate.InlineContainerOffset, layout.Size));
        if (FindPage(ref offset, layout.Size.Block, postponedBox.ClipOffset, out var page))
        {
            var relativeOffset = place.RelativeOffset + candidate.Direction.ToPhysical(candidate.InlineContainerOffset, default, default);
            LayoutParts(container, box, layout, page, offset, postponedBox.ClipOffset, relativeOffset);
        }
    }

    // The place of an absolute box as if there was only one long page. Its container can have
    // another direction than the pages.
    private LogicalOffset FindFlowOffset(LayoutBox container, BoxPlace place, LogicalRect rect)
    {
        var direction = container.Style.Direction;
        var part = place.Fragment;
        var size = new LogicalSize(part.GetSize(direction).Inline, container.GetTotalBlockSize(direction));
        var wholeRect = new LogicalRect(new LogicalOffset(LayoutUnit.Zero, -part.Part!.PreviousBlockSize), size);
        var boxRect = direction.ToPhysical(rect, direction.ToPhysical(size));
        var offset = place.FlowOffset + direction.ToPhysical(wholeRect, part.Size).Offset + boxRect.Offset;
        var page = _pages[place.Page];
        var logicalRect = Direction.ToLogical(new PhysicalRect(offset, boxRect.Size), page.Content.Size);
        return logicalRect.Offset + new LogicalOffset(LayoutUnit.Zero, page.Start);
    }

    private LogicalOffset GetFlowOffset(BoxPlace place)
    {
        var page = _pages[place.Page];
        var rect = Direction.ToLogical(new PhysicalRect(place.FlowOffset, place.Fragment.Size), page.Content.Size);
        return rect.Offset + new LogicalOffset(LayoutUnit.Zero, page.Start);
    }

    private int FindPage(LayoutUnit offset, LayoutUnit blockSize, LayoutUnit? clipOffset)
    {
        var target = clipOffset is { } clip
            ? LayoutUnit.Max(offset, clip)
            : offset;
        for (var i = 0; i < _pages.Count; i++)
        {
            var end = _pages[i].Start + _pages[i].BlockSize;
            if (target < end || (target == end && blockSize.IsZero))
            {
                return i;
            }
        }

        var last = _pages[^1];
        var distance = offset - last.Start - last.BlockSize;
        return _pages.Count + (int)MathF.Floor(distance.ToSingle() / last.BlockSize.ToSingle());
    }

    // Content that cannot break can hang over several pages.
    private void CreatePagesForOverflow(BoxFragment fragment, int page, LayoutUnit offset)
    {
        var blockSize = fragment.GetSize(Direction).Block;
        if (fragment.Node is LayoutBox { HidesBlockOverflow: false })
        {
            blockSize = LayoutUnit.Max(blockSize, Direction.ToLogical(Tree.MeasureOverflow(fragment)).Block);
        }

        var overflow = offset + blockSize - _pages[page].BlockSize;
        while (overflow > LayoutUnit.Zero)
        {
            page++;
            if (!CreatePages(page))
            {
                return;
            }

            overflow -= _pages[page].BlockSize;
        }
    }

    // Makes the fragment a child of its container, on the same page or on the closest one before
    // it.
    private void Attach(LayoutBox container, BoxPlace place, LayoutUnit? clipOffset)
    {
        var parent = FindOrAddParent(container, place.Page);
        parent.Fragment.AddPostponedBox(new FragmentLink(place.Fragment, GetDistance(parent, place)));
        if (Tree.HasAnchors && AnchorCollector.HasAnchors(place.Fragment))
        {
            AddAnchors(place, null);
        }

        Collect(place, clipOffset);

        // An absolute box can contain others that relate to an ancestor, for example with
        // "position: fixed".
        foreach (var box in place.Fragment.OutOfFlowBoxes)
        {
            AddBoxInside(box, place);
        }
    }

    // If the container or something around it ended before the page, an empty part of it is there.
    // This only matters for clips and transforms, and the last part is good enough for everything
    // else.
    private BoxPlace FindOrAddParent(LayoutBox container, int page)
    {
        var last = FindParent(container, page);
        if (last.Page >= page)
        {
            return last;
        }

        BoxPlace? ancestor = null;
        var endedBoxes = new Stack<LayoutBox>();
        for (var box = container; !IsPage(box); box = FindContainer(box))
        {
            if ((FindPlace(_containers, box, page) ?? FindPlace(_emptyParts, box, page)) is { } place)
            {
                ancestor = place;
                break;
            }

            if (box.ShapesOverflow)
            {
                endedBoxes.Push(box);
            }
        }

        if (endedBoxes.Count == 0)
        {
            return ancestor ?? last;
        }

        var parent = ancestor ?? new BoxPlace(_pages[page].Content, page, default, default);
        foreach (var box in endedBoxes)
        {
            parent = AddEmptyPart(box, parent);
        }

        return parent;
    }

    // The part is at the start of the page.
    private BoxPlace AddEmptyPart(LayoutBox box, BoxPlace parent)
    {
        var last = FindParent(box, parent.Page);
        var part = EmptyPart.Create(box, last.Fragment);
        var offset = new LogicalOffset(GetFlowOffset(last).Inline, LayoutUnit.Zero);
        var place = new BoxPlace(part, parent.Page, ToPhysical(offset, part, parent.Page) + last.RelativeOffset, last.RelativeOffset);
        parent.Fragment.AddPostponedBox(new FragmentLink(part, GetDistance(parent, place)));
        AddPlace(_emptyParts, box, place);
        return place;
    }

    private static BoxPlace? FindPlace(Dictionary<LayoutBox, List<BoxPlace>> boxes, LayoutBox box, int page)
    {
        return boxes.TryGetValue(box, out var places) && places.FindLast(place => place.Page == page) is { Fragment: not null } place
            ? place
            : null;
    }

    private BoxPlace FindParent(LayoutBox container, int page)
    {
        var places = _containers[container];
        return places.FindLast(place => place.Page <= page) is { Fragment: not null } last
            ? last
            : places[0];
    }

    private bool IsPage(LayoutBox box)
    {
        return box is LayoutBlock { IsColumnContent: true } || box == Tree.Root;
    }

    private LayoutBox FindContainer(OutOfFlowBox box)
    {
        if (box.InlineContainer is not null)
        {
            return box.InlineContainer.FindContainingBox()!;
        }

        return FindContainer(box.Box);
    }

    private LayoutBox FindContainer(LayoutBox box)
    {
        var container = box.FindContainingBox() ?? Tree.Root;
        while (box.IsAbsolute && !OutOfFlowLayout.IsContainer(container, box))
        {
            container = container.FindContainingBox() ?? Tree.Root;
        }

        return container;
    }

    private readonly struct Page
    {
        public BoxFragment Content { get; }

        // The height of all pages before this one
        public LayoutUnit Start { get; }

        public LayoutUnit BlockSize { get; }

        public Page(BoxFragment content, LayoutUnit start, LayoutUnit blockSize)
        {
            Content = content;
            Start = start;
            BlockSize = blockSize;
        }
    }

    // An absolute box, and the fragment of its container that it was found in
    private readonly struct PostponedBox
    {
        public OutOfFlowBox Box { get; }

        public BoxPlace Place { get; }

        public LayoutUnit? ClipOffset { get; }

        public LayoutBox Container => (LayoutBox)Place.Fragment.Node;

        public PostponedBox(OutOfFlowBox box, BoxPlace place, LayoutUnit? clipOffset)
        {
            Box = box;
            Place = place;
            ClipOffset = clipOffset;
        }
    }
}
