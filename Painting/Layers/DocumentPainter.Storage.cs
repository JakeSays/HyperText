using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Layers;
using HyperText.Painting.Display;

namespace HyperText.Painting.Layers;

// Keeps the drawing steps of boxes for the next page. In a large document, a small change then only
// needs new steps for the changed boxes and those around them.
internal sealed partial class DocumentPainter
{
    private readonly Stack<Recording> _recordings = new();

    // What the steps since the start of the page depend on
    private readonly List<StoredScroll> _scrolls = [];
    private int _scrollbarCount;

    // The number of parts that can look different although their box is the same
    private int _changeableCount;

    // Something around a transformed box can have an influence on its backgrounds, and a printed
    // page contains links.
    protected override bool CanStoreBoxes => !_scene.Paper.IsPaper && !IsTextMask && !IsTransformed && !Tree.IsImage;

    protected override bool AddStoredBox(BoxFragment box, PhysicalOffset offset, PaintPhase phase)
    {
        if ((box.StoredDrawing as StoredDrawing)?[phase] is not { } part || !part.IsValid(offset, Tree.ScrollbarPointer))
        {
            _recordings.Push(new Recording(_list.Mark(), _scrolls.Count, _scrollbarCount, _changeableCount, _list.HasBlending));
            return false;
        }

        if (!part.List.Entries.IsEmpty)
        {
            _list.Add(part.FindStep(offset));
        }

        // A box around this one can be stored, too.
        _scrolls.AddRange(part.Scrolls.AsSpan());
        _scrollbarCount += part.HasScrollbars
            ? 1
            : 0;
        return true;
    }

    protected override void StoreBox(BoxFragment box, PhysicalOffset offset, PaintPhase phase)
    {
        var start = _recordings.Pop();
        var isChangeable = _changeableCount != start.ChangeableCount || _backgrounds.HasFixedImages;
        if (isChangeable || _list.HasBlending != start.HasBlending || _list.HasBackdrop)
        {
            return;
        }

        var scrolls = ImmutableArray.Create(CollectionsMarshal.AsSpan(_scrolls)[start.ScrollCount..]);
        var part = new StoredPart(_list.Cut(start.Mark), offset, scrolls, _scrollbarCount != start.ScrollbarCount, Tree.ScrollbarPointer);
        if (box.StoredDrawing is not StoredDrawing drawing)
        {
            drawing = new StoredDrawing();
            box.StoredDrawing = drawing;
        }

        drawing[phase] = part;
        if (!part.List.Entries.IsEmpty)
        {
            _list.Add(part.FindStep(offset));
        }
    }

    protected override void AddScrollPosition(BoxFragment box)
    {
        _scrolls.Add(new StoredScroll(box));
    }

    // The state of the painter at the start of a box
    private readonly struct Recording
    {
        public DisplayListMark Mark { get; }

        public int ScrollCount { get; }

        public int ScrollbarCount { get; }

        public int ChangeableCount { get; }

        public bool HasBlending { get; }

        public Recording(DisplayListMark mark, int scrollCount, int scrollbarCount, int changeableCount, bool hasBlending)
        {
            Mark = mark;
            ScrollCount = scrollCount;
            ScrollbarCount = scrollbarCount;
            ChangeableCount = changeableCount;
            HasBlending = hasBlending;
        }
    }
}
