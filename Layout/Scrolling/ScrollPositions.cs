using System.Collections.Generic;
using System.Numerics;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Snapping;
using HyperText.Style.Containers;

namespace HyperText.Layout.Scrolling;

// Remembers how far the user has scrolled each box, also if all boxes are created again. The
// numbers are CSS pixels, so another zoom does not matter.
internal sealed class ScrollPositions
{
    private readonly Dictionary<ScrollTarget, Vector2> _positions = [];

    // The positions within the limits of the last layout. During a frame, a box can be too small
    // for a moment, so the original ones only change at its end.
    private readonly Dictionary<ScrollTarget, Vector2> _usedPositions = [];

    // The places at which the content of the boxes stops, from the last frame
    private readonly Dictionary<ScrollTarget, SnapContainer> _snaps = [];

    // The results of the last layout
    private readonly Dictionary<ScrollTarget, ScrollState> _states = [];

    // The boxes that the user has scrolled at least once, so that they do not return to their first
    // position anymore
    private readonly HashSet<ScrollTarget> _scrolledBoxes = [];

    // The sides toward which the user has moved the content of a box the last time
    private readonly Dictionary<ScrollTarget, ContainerSides> _scrolledSides = [];

    public PhysicalOffset Find(LayoutBox box)
    {
        var position = _positions.GetValueOrDefault(new ScrollTarget(box)) * box.Tree.PageScale;
        return new PhysicalOffset(LayoutUnit.Round(position.X), LayoutUnit.Round(position.Y));
    }

    public void Change(LayoutBox box, PhysicalOffset position)
    {
        var target = new ScrollTarget(box);
        _positions[target] = Convert(box, position);
        _scrolledBoxes.Add(target);
    }

    public bool HasScrolled(LayoutBox box)
    {
        return _scrolledBoxes.Contains(new ScrollTarget(box));
    }

    // The result of the last frame, or null
    public SnapContainer? FindSnaps(LayoutBox box)
    {
        return _snaps.GetValueOrDefault(new ScrollTarget(box));
    }

    // Changes the areas at which the content of a box has stopped.
    public void ChangeSnapTargets(LayoutBox box, SnapTargets targets)
    {
        var target = new ScrollTarget(box);
        if (_snaps.TryGetValue(target, out var snaps))
        {
            _snaps[target] = new SnapContainer(snaps, targets);
        }
    }

    // Remembers in which direction the content of a box has moved. This is only for movements such
    // as those of the wheel, and not for a jump to a certain place.
    public void RememberDirection(LayoutBox box, PhysicalOffset distance)
    {
        const ContainerSides Horizontal = ContainerSides.Left | ContainerSides.Right;
        const ContainerSides Vertical = ContainerSides.Top | ContainerSides.Bottom;
        var target = new ScrollTarget(box);
        var sides = _scrolledSides.GetValueOrDefault(target);
        if (!distance.Left.IsZero)
        {
            sides &= ~Horizontal;
            sides |= distance.Left > LayoutUnit.Zero
                ? ContainerSides.Right
                : ContainerSides.Left;
        }

        if (!distance.Top.IsZero)
        {
            sides &= ~Vertical;
            sides |= distance.Top > LayoutUnit.Zero
                ? ContainerSides.Bottom
                : ContainerSides.Top;
        }

        _scrolledSides[target] = sides;
    }

    public ContainerSides FindScrolledSides(ScrollTarget target)
    {
        return _scrolledSides.GetValueOrDefault(target);
    }

    public void StartLayout()
    {
        _states.Clear();
    }

    // The result of the current layout, or null if the box cannot scroll
    public ScrollState? FindState(ScrollTarget target)
    {
        return _states.GetValueOrDefault(target);
    }

    // Finds the areas at which the content of any box has stopped.
    public HashSet<ScrollTarget> FindSnapTargets(bool isHorizontal)
    {
        var targets = new HashSet<ScrollTarget>();
        foreach (var state in _states.Values)
        {
            if (state.Snaps?.Targets.Find(isHorizontal) is { } target)
            {
                targets.Add(target);
            }
        }

        return targets;
    }

    // Remembers the result of a layout until the end of the frame.
    public void SetState(LayoutBox box, ScrollState state)
    {
        var target = new ScrollTarget(box);
        if (state.Position != default || _positions.ContainsKey(target))
        {
            _usedPositions[target] = Convert(box, state.Position);
        }

        _states[target] = state;
    }

    public void FinishFrame()
    {
        foreach (var (target, position) in _usedPositions)
        {
            if (position == default)
            {
                _positions.Remove(target);
            }
            else
            {
                _positions[target] = position;
            }
        }

        _usedPositions.Clear();
        _snaps.Clear();
        foreach (var (target, state) in _states)
        {
            if (state.Snaps is { } snaps)
            {
                _snaps.Add(target, snaps);
            }
        }

        _states.Clear();
    }

    private static Vector2 Convert(LayoutBox box, PhysicalOffset position)
    {
        return new Vector2(position.Left.ToSingle(), position.Top.ToSingle()) / box.Tree.PageScale;
    }
}
