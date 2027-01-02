using System;
using System.Diagnostics;
using System.Numerics;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Painting.Scrolling;
using HyperText.Style.Selectors;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Html;

// Boxes in the message with scroll bars of their own
public abstract partial class HtmlController
{
    // The wheel moves everything at the same speed as the container around the message.
    private const double WheelStep = 50;

    // As in Chrome, the arrow keys and the buttons of a scroll bar move the content by this
    // distance, and the page keys by this share of the visible part.
    private const double LineStep = 40;
    private const double PageShare = 0.875;

    // During this time, the wheel moves the same box as before, unless the mouse moves further than
    // this. Otherwise, the message around a box would start to move at the end of the content of
    // the box.
    private static readonly TimeSpan WheelPause = TimeSpan.FromMilliseconds(500);
    private const double WheelTolerance = 10;

    // When the button of a scroll bar scrolls again while the user holds it
    private static readonly TimeSpan FirstRepetition = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan NextRepetition = TimeSpan.FromMilliseconds(50);

    // The box that the wheel has moved the last time, or null for the container around the message
    private ScrollTarget? _wheelTarget;
    private long _wheelTime;
    private ViewPoint _wheelPlace;

    // The movement that was less than a pixel
    private ViewVector _scrollRemainder;

    // The scroll bar that the user holds, or null
    private ScrollbarPress? _scrollbarPress;
    private ControllerTimer? _repetitionTimer;

    // Whether something else can be under the mouse after the next layout, because the content of a
    // box moves.
    private bool _hasScrolledBox;

    // Where the user has put the finger, and the box that moves with it
    private ViewPoint _touchPlace;
    private int? _touchId;
    private ScrollTarget? _touchTarget;

    internal bool OverlayScrollBars
    {
        get;
        set => ChangeLook(ref field, value);
    }

    // Whether the last touch is on a box that the user can move to the side with a finger. If it is
    // not, the movement belongs to the container around the control.
    internal bool AllowsHorizontalTouch { get; private set; }

    // The same for movements up and down
    internal bool AllowsVerticalTouch { get; private set; }

    // Scrolls the box under the mouse with the wheel. The steps are positive for a movement up or
    // to the left. The result is false if the container around the control has to move.
    internal bool TurnWheel(PointerInput pointer, ViewVector steps)
    {
        // With the Control key, an application usually changes the zoom.
        if (_loadedDocument is null || pointer.Modifiers.HasFlag(InputModifiers.Control))
        {
            return false;
        }

        if (pointer.Modifiers is InputModifiers.Shift && steps.X == 0)
        {
            steps = new ViewVector(steps.Y, 0);
        }

        var distance = steps * -WheelStep;
        var place = pointer.WindowPosition;
        var container = FindWheelContainer(pointer.Position, place, distance);
        _wheelTime = Stopwatch.GetTimestamp();
        _wheelPlace = place;
        _wheelTarget = container is null
            ? null
            : new ScrollTarget(container.Box);
        if (container is null)
        {
            // The container around the message moves now.
            ChangeWindowMovement(null);
            return false;
        }

        ScrollByUser(container, distance);
        WaitForSnap(container, distance);
        return true;
    }

    // Moves a box with a finger, or after the user has lifted it. The number is another one for
    // each touch. The result is false if the box cannot move.
    internal bool MoveTouch(int id, ViewVector distance)
    {
        if (CurrentPage is not { } page)
        {
            return false;
        }

        if (_touchId != id)
        {
            _touchId = id;
            _hasTouchedHorizontally = false;
            _hasTouchedVertically = false;
            _touchTarget = FindHit(_touchPlace) is { } hit && FindMovableContainer(hit.Node, distance) is { } movable
                ? new ScrollTarget(movable.Box)
                : null;
        }

        if (_touchTarget is not { } target || page.Scrollers.Find(target) is not { } container)
        {
            return false;
        }

        ScrollByUser(container, distance);
        _hasTouchedHorizontally |= distance.X != 0;
        _hasTouchedVertically |= distance.Y != 0;
        return true;
    }

    // A toolkit has to know before the first movement whether there is anything to scroll.
    private void PrepareTouch(PointerInput pointer)
    {
        _touchPlace = pointer.Position;
        var container = pointer.IsMouse
            ? null
            : FindContainer(_touchPlace);
        AllowsHorizontalTouch = container?.AllowsUser(true) is true;
        AllowsVerticalTouch = container?.AllowsUser(false) is true;
    }

    private ScrollContainer? FindContainer(ViewPoint point)
    {
        return FindHit(point) is { } hit
            ? CurrentPage?.Scrollers.FindAround(hit.Node)
            : null;
    }

    private ScrollContainer? FindWheelContainer(ViewPoint point, ViewPoint windowPlace, ViewVector distance)
    {
        var movement = windowPlace - _wheelPlace;
        var isSameTurn = Stopwatch.GetElapsedTime(_wheelTime) < WheelPause
            && Math.Abs(movement.X) <= WheelTolerance
            && Math.Abs(movement.Y) <= WheelTolerance;
        if (isSameTurn && _wheelTarget is null)
        {
            return null;
        }

        if (isSameTurn && CurrentPage?.Scrollers.Find(_wheelTarget!.Value) is { } sameContainer)
        {
            return sameContainer;
        }

        return FindHit(point) is { } hit
            ? FindMovableContainer(hit.Node, distance)
            : null;
    }

    // The innermost box around a node that the user can still move in a direction. The result is
    // null if this is the container around the message.
    private ScrollContainer? FindMovableContainer(LayoutNode? node, ViewVector distance)
    {
        if (CurrentPage is not { } page || _loadedDocument is not { } loadedDocument)
        {
            return null;
        }

        var step = new PhysicalOffset(LayoutUnit.FromPixels(Math.Sign(distance.X)), LayoutUnit.FromPixels(Math.Sign(distance.Y)));
        var isHorizontal = Math.Abs(distance.X) > Math.Abs(distance.Y);
        for (var container = page.Scrollers.FindAround(node); container is not null; container = page.Scrollers.FindOuter(container))
        {
            var canMove = container.LimitForUser(loadedDocument.FindScrollPosition(container.Box), step) != default;
            if (canMove || (container.AllowsUser(isHorizontal) && container.KeepsOthers(isHorizontal)))
            {
                return container;
            }
        }

        return null;
    }

    // The styles of the message can depend on the direction, but not on that of a jump to a certain
    // place.
    private void ScrollByUser(ScrollContainer container, ViewVector distance, bool isJump = false)
    {
        if (_loadedDocument is null)
        {
            return;
        }

        StopMovement(container.Box);
        _loadedDocument.ScrollMarks.Release(container.Box);
        var exactDistance = (distance * Host.Scaling) + _scrollRemainder;
        var pixels = new ViewVector(Math.Round(exactDistance.X), Math.Round(exactDistance.Y));
        _scrollRemainder = exactDistance - pixels;
        var position = _loadedDocument.FindScrollPosition(container.Box);
        var movement = container.LimitForUser(position, new PhysicalOffset(LayoutUnit.FromPixels(pixels.X), LayoutUnit.FromPixels(pixels.Y)));
        if (!isJump)
        {
            _loadedDocument.RememberDirection(container.Box, movement);
        }

        ScrollBox(container.Box, position + movement);
        UpdateSnapTargets(container.Box);
    }

    private void ScrollBox(LayoutBox box, PhysicalOffset position)
    {
        if (_loadedDocument?.Scroll(box, position) is true)
        {
            _hasScrolledBox = true;
            UpdateScrolledPage();
        }
    }

    // The text in the box moves, but the rest of the message stays in its place.
    private void UpdateScrolledPage()
    {
        _isFollowingScroller = true;
        UpdatePage();
    }

    // Scrolls the boxes around something in the message until the user can see it there. The node
    // is the innermost box around it. The result is its new place in the control.
    private ViewRect ShowInBoxes(LayoutNode? node, ViewRect area, double margin)
    {
        if (CurrentPage is not { } page)
        {
            return area;
        }

        var movement = new ScrollMovement(
            FindPageArea(area),
            ScrollPlacement.Nearest,
            ScrollPlacement.Nearest,
            LayoutUnit.FromPixels(margin * Host.Scaling));
        movement.MoveAll(page.Scrollers, node);
        if (node is not null)
        {
            PinMarks(node);
        }

        return MoveBoxes(movement);
    }

    private ViewRect MoveBoxes(ScrollMovement movement)
    {
        foreach (var step in movement.Steps)
        {
            _loadedDocument?.ChangeSnapTargets(step.Box, step.Targets);
            MoveTo(step.Box, step.Position, step.IsSmooth);
        }

        return FindBounds(movement.Area);
    }

    private PhysicalRect FindPageArea(ViewRect area)
    {
        var end = FindPlace(area.BottomRight);
        var start = FindPlace(area.TopLeft);
        return new PhysicalRect(start, new PhysicalSize(end.Left - start.Left, end.Top - start.Top));
    }

    // Scrolls the box with the focus, or the one where the user has clicked. The result is false if
    // the container around the message has to do this.
    private protected bool ScrollBoxWithKey(LayoutNode? node, InputKey key, bool isBackward)
    {
        const double Everything = 1e7;
        var direction = FindScrollDirection(key, isBackward);
        if (direction == default || FindMovableContainer(node, direction) is not { } container)
        {
            return false;
        }

        var step = key switch
        {
            InputKey.Up or InputKey.Down or InputKey.Left or InputKey.Right => LineStep,
            InputKey.Home or InputKey.End => Everything,
            _ => FindPageStep(container, false),
        };
        var isJump = key is InputKey.Home or InputKey.End;
        if (!MoveToSnap(container, CreateKeyStrategy(container, key, direction), isJump))
        {
            ScrollByUser(container, direction * step, isJump);
        }

        return true;
    }

    private static ViewVector FindScrollDirection(InputKey key, bool isBackward)
    {
        return key switch
        {
            InputKey.Space when isBackward => new ViewVector(0, -1),
            InputKey.Space => new ViewVector(0, 1),
            _ when isBackward => default,
            InputKey.Up or InputKey.PageUp or InputKey.Home => new ViewVector(0, -1),
            InputKey.Down or InputKey.PageDown or InputKey.End => new ViewVector(0, 1),
            InputKey.Left => new ViewVector(-1, 0),
            InputKey.Right => new ViewVector(1, 0),
            _ => default,
        };
    }

    private double FindPageStep(ScrollContainer container, bool isHorizontal)
    {
        var size = container.State.PreferredArea.Size;
        var length = isHorizontal
            ? size.Width
            : size.Height;
        return Math.Max(1, length.ToDouble() * PageShare / Host.Scaling);
    }

    // Shows which part of a scroll bar is under the mouse.
    private void ShowScrollbarHover(ScrollbarHit? hit)
    {
        var pressedPart = _scrollbarPress?.Part ?? ScrollbarPart.None;
        var pointer = hit is null
            ? null
            : new ScrollbarPointer(new ScrollTarget(hit.Places.Box), hit.Places.State.IsHorizontal, hit.Part, pressedPart);
        if (_scrollbarPress is { } press && (hit is null || !press.IsMouseAtPart))
        {
            // The pressed part keeps its look while the mouse is somewhere else.
            pointer = new ScrollbarPointer(press.Target, press.IsHorizontal, ScrollbarPart.None, press.Part);
        }

        if (_loadedDocument?.ChangeScrollbarPointer(pointer) is true)
        {
            UpdateScrolledPage();
        }
    }

    // The result is false if the button of the mouse does not have an effect on the scroll bar.
    private bool PressScrollbar(PointerInput pointer, ScrollbarHit hit)
    {
        var centersThumb = hit.Part is ScrollbarPart.Thumb or ScrollbarPart.BackTrack or ScrollbarPart.ForwardTrack
            && (pointer.IsMiddlePressed || pointer.Modifiers is InputModifiers.Shift);
        if (!pointer.IsLeftPressed && !centersThumb)
        {
            return false;
        }

        Host.Focus(true);
        _scrollbarPress = new ScrollbarPress(hit, FindPagePoint(pointer.Position), centersThumb);
        ShowScrollbarHover(hit);
        if (centersThumb)
        {
            MoveThumb(_scrollbarPress);
        }
        else if (_scrollbarPress.Part is not ScrollbarPart.Thumb)
        {
            RepeatScrollbarStep();
            _repetitionTimer ??= CreateRepetitionTimer();
            _repetitionTimer.Interval = FirstRepetition;
            _repetitionTimer.Start();
        }

        return true;
    }

    private ControllerTimer CreateRepetitionTimer()
    {
        var timer = Host.CreateTimer();
        timer.Tick += () =>
        {
            timer.Interval = NextRepetition;
            RepeatScrollbarStep();
        };
        return timer;
    }

    private void ContinueScrollbarPress(ScrollbarPress press, ViewPoint point)
    {
        var hit = FindHit(point)?.Scrollbar;
        press.MoveMouse(FindPagePoint(point), hit);
        if (press.Part is ScrollbarPart.Thumb)
        {
            MoveThumb(press);
        }
        else
        {
            ShowScrollbarHover(hit);
        }
    }

    private void EndScrollbarPress()
    {
        _repetitionTimer?.Stop();
        if (_scrollbarPress is { } press)
        {
            _scrollbarPress = null;
            ShowScrollbarHover(null);
            EndUserMovement(press.Target, press.IsHorizontal, !press.IsHorizontal);
            RepeatHover();
        }
    }

    private void MoveThumb(ScrollbarPress press)
    {
        var box = press.Places.Box;
        if (_loadedDocument is not null && press.Places.ThumbWay > 0)
        {
            StopMovement(box);
            _loadedDocument.ScrollMarks.Release(box);
            ScrollBox(box, press.FindPosition(_loadedDocument.FindScrollPosition(box)));
            UpdateSnapTargets(box);
        }
    }

    // Does what a button of a scroll bar or the area beside the thumb is for.
    private void RepeatScrollbarStep()
    {
        if (_scrollbarPress is not { IsMouseAtPart: true } press || CurrentPage?.Scrollers.Find(press.Target) is not { } container)
        {
            return;
        }

        var isTrack = press.Part is ScrollbarPart.BackTrack or ScrollbarPart.ForwardTrack;
        if (isTrack && press.IsThumbAtMouse(container))
        {
            return;
        }

        var distance = press.Part switch
        {
            ScrollbarPart.StartBackButton or ScrollbarPart.EndBackButton => -LineStep,
            ScrollbarPart.StartForwardButton or ScrollbarPart.EndForwardButton => LineStep,
            ScrollbarPart.BackTrack => -FindPageStep(container, press.IsHorizontal),
            ScrollbarPart.ForwardTrack => FindPageStep(container, press.IsHorizontal),
            ScrollbarPart.None or ScrollbarPart.Bar or ScrollbarPart.Track or ScrollbarPart.Thumb => 0,
            _ => throw new InvalidOperationException($"The part {press.Part} is not defined."),
        };
        var movement = press.IsHorizontal
            ? new ViewVector(distance, 0)
            : new ViewVector(0, distance);
        ScrollByUser(container, movement);
    }

    // Scrolls the box in which the user has started a selection if the mouse is outside it. The
    // result is false if this is not possible.
    private bool ScrollSelectedBox(ViewPoint point)
    {
        if (FindSelectedContainer(point, out var excess) is not { } container)
        {
            return false;
        }

        ScrollByUser(container, excess, true);
        return true;
    }

    // The innermost box around the start of the selection that can move toward the mouse
    private ScrollContainer? FindSelectedContainer(ViewPoint point, out ViewVector excess)
    {
        excess = default;
        if (CurrentPage is not { } page || _loadedDocument is not { } loadedDocument || loadedDocument.Document.Selection.Anchor?.Node is not { } start)
        {
            return null;
        }

        for (var container = page.Scrollers.FindAround(page.Text.FindBox(start)); container is not null; container = page.Scrollers.FindOuter(container))
        {
            var area = FindBounds(container.VisibleArea);
            excess = new ViewVector(FindExcess(point.X - area.Left, area.Width), FindExcess(point.Y - area.Top, area.Height));
            var step = new PhysicalOffset(LayoutUnit.FromPixels(Math.Sign(excess.X)), LayoutUnit.FromPixels(Math.Sign(excess.Y)));
            if (container.LimitForUser(loadedDocument.FindScrollPosition(container.Box), step) != default)
            {
                return container;
            }
        }

        return null;
    }

    private Vector2 FindPagePoint(ViewPoint point)
    {
        var scaling = Host.Scaling;
        return new Vector2((float)(point.X * scaling), (float)(point.Y * scaling));
    }
}
