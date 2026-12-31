using System.Collections.Generic;
using System.Collections.Immutable;
using System.Drawing;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Placements;

// Collects the items of a page in the order of drawing. Clips, transformations and effects become
// groups around the items that they apply to.
internal sealed class DrawingOrderList
{
    // A dropped group leaves an empty item, because later places in the list are already known.
    private readonly List<DrawingItem> _items = [];
    private readonly List<OpenGroup> _groups = [];
    private readonly Stack<Frame> _frames = new();

    // The number of all items except groups, which shows whether a group is empty
    private int _contentCount;

    // The coordinates of the next items
    public PlacementSpace Space { get; private set; }

    public DrawingOrderList(PlacementSpace space)
    {
        Space = space;
    }

    // The next clips and transformations only apply until the call of "Restore" that belongs to
    // this one.
    public void Save()
    {
        _frames.Push(new Frame(_groups.Count, Space));
    }

    public void Restore()
    {
        var frame = _frames.Pop();
        while (_groups.Count > frame.GroupCount)
        {
            CloseGroup();
        }

        Space = frame.Space;
    }

    // Everything that follows is only visible in an area, which has the current coordinates.
    public void Clip(ClipShape clip)
    {
        FindFreeGroup().Clips.Add(clip);
    }

    public void Transform(Matrix4x4 matrix)
    {
        Transform(matrix, Space.Units);
    }

    // The matrix is that of the layout, and the new units are those of the next items.
    public void Transform(Matrix4x4 matrix, PlacementUnits innerUnits)
    {
        var convertedMatrix = innerUnits.ConvertMatrix(matrix, Space.Units);
        if (PlacementMatrix.Create(convertedMatrix) is null)
        {
            Space = new PlacementSpace(innerUnits, Space.Matrix);
            return;
        }

        FindFreeGroup().ContentTransform = convertedMatrix;
        Space = new PlacementSpace(innerUnits, PlacementMatrix.Combine(convertedMatrix, Space.Matrix));
    }

    // The effects apply to everything until the end of the current part between "Save" and
    // "Restore".
    public void BeginEffects(PlacementOwner owner, GroupEffects effects)
    {
        var group = OpenNewGroup();
        group.Owner = owner;
        group.Effects = effects;
    }

    public void Add(DrawingItemKind kind, Placement placement, DrawnParts parts = DrawnParts.None)
    {
        _items.Add(new DrawingItem(kind, placement, parts));
        _contentCount++;
        Include(placement.Bounds);
    }

    // Collects the next items separately, for a plane in space. They have other coordinates than
    // those before.
    public void BeginCapture(PlacementSpace space)
    {
        Save();
        OpenNewGroup().IsCapture = true;
        Space = space;
    }

    // Removes the items since the start of the capture from the list, and returns them.
    public CapturedItems EndCapture()
    {
        var capture = _groups[^1];
        _groups.RemoveAt(_groups.Count - 1);
        Space = _frames.Pop().Space;
        var start = capture.Index + 1;
        var items = _items.GetRange(start, _items.Count - start);
        _items.RemoveRange(capture.Index, _items.Count - capture.Index);
        _contentCount = capture.ContentCount;
        return new CapturedItems(items, capture.Bounds, capture.HasBlending);
    }

    // Adds captured items to the list. This is possible several times.
    public void Add(CapturedItems items)
    {
        _items.AddRange(items.Items);
        _contentCount++;
        if (items.Bounds is { } bounds)
        {
            Include(bounds);
        }

        if (items.HasBlending)
        {
            MarkBlending();
        }
    }

    public ImmutableArray<DrawingItem> Build()
    {
        var result = ImmutableArray.CreateBuilder<DrawingItem>(_items.Count);
        foreach (var item in _items)
        {
            if (!IsDropped(item))
            {
                result.Add(item);
            }
        }

        return result.DrainToImmutable();
    }

    private static bool IsDropped(DrawingItem item)
    {
        return item.Placement is null;
    }

    // A group of the current part that does not have any content or transformation yet, or a new
    // one
    private OpenGroup FindFreeGroup()
    {
        var start = _frames.TryPeek(out var frame)
            ? frame.GroupCount
            : 0;
        return _groups.Count > start && _groups[^1] is { IsCapture: false, Effects: null, ContentTransform: null } group && group.ContentCount == _contentCount
            ? group
            : OpenNewGroup();
    }

    private OpenGroup OpenNewGroup()
    {
        var group = new OpenGroup(_items.Count, _contentCount, Space);
        _groups.Add(group);
        _items.Add(default);
        return group;
    }

    private void CloseGroup()
    {
        var group = _groups[^1];
        _groups.RemoveAt(_groups.Count - 1);
        if (group.ContentCount == _contentCount)
        {
            if (group.Effects is not { IsVisibleIfEmpty: true })
            {
                return;
            }

            // The groups around this one are not empty anymore.
            group.Include(group.Effects.ReferenceBounds);
            _contentCount++;
        }

        // The colors of the items also mix with what is behind this group, unless it is isolated.
        var isIsolated = group.Effects is not null;
        if (group.HasBlending && !isIsolated)
        {
            MarkBlending();
        }

        var bounds = group.FindOuterBounds();
        Include(bounds);
        if (group.Effects is { HasEffects: false } && !group.HasBlending)
        {
            // Nothing in the group depends on its isolation.
            return;
        }

        if (group.Effects is { HasBlending: true })
        {
            MarkBlending();
        }

        var placement = new GroupPlacement(
            group.Owner,
            bounds,
            group.OuterSpace.Matrix,
            [.. group.Clips],
            group.ContentTransform,
            group.Effects);
        _items[group.Index] = new DrawingItem(DrawingItemKind.GroupStart, placement);
        _items.Add(new DrawingItem(DrawingItemKind.GroupEnd, placement));
    }

    private void Include(RectangleF bounds)
    {
        if (_groups.Count > 0)
        {
            _groups[^1].Include(bounds);
        }
    }

    private void MarkBlending()
    {
        if (_groups.Count > 0)
        {
            _groups[^1].HasBlending = true;
        }
    }

    // The state before a call of "Save"
    private readonly struct Frame
    {
        public int GroupCount { get; }

        public PlacementSpace Space { get; }

        public Frame(int groupCount, PlacementSpace space)
        {
            GroupCount = groupCount;
            Space = space;
        }
    }

    // A group whose end is not known yet
    private sealed class OpenGroup
    {
        // The place of its start in the list
        public int Index { get; }

        // The number of items before the group
        public int ContentCount { get; }

        public PlacementSpace OuterSpace { get; }

        public List<ClipShape> Clips { get; } = [];

        public Matrix4x4? ContentTransform { get; set; }

        public PlacementOwner Owner { get; set; }

        public GroupEffects? Effects { get; set; }

        // Whether this only separates items from the others for some time.
        public bool IsCapture { get; set; }

        // Whether the colors of something in the group mix with those behind it.
        public bool HasBlending { get; set; }

        // The area of the content in its own coordinates
        public RectangleF? Bounds { get; private set; }

        public OpenGroup(int index, int contentCount, PlacementSpace outerSpace)
        {
            Index = index;
            ContentCount = contentCount;
            OuterSpace = outerSpace;
        }

        public void Include(RectangleF bounds)
        {
            Bounds = Bounds is { } previous
                ? RectangleF.Union(previous, bounds)
                : bounds;
        }

        // The visible area in the coordinates around the group
        public RectangleF FindOuterBounds()
        {
            var bounds = Bounds ?? default;
            var rect = new PaintRect(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
            if (ContentTransform is { } matrix)
            {
                rect = rect.Transform(matrix);
            }

            var result = RectangleF.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
            foreach (var clip in Clips)
            {
                result.Intersect(clip.Bounds);
            }

            return result;
        }
    }
}
