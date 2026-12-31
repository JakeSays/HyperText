using System;
using System.Diagnostics;
using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.GestureRecognizers;
using Avalonia.Threading;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Painting.Scrolling;
using HyperText.Style.Selectors;
using Vector = Avalonia.Vector;

namespace HyperText.Controls.Html;

// Boxes in the message with scroll bars of their own
public abstract partial class HtmlControl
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

    /// <summary>Defines the property <see cref="OverlayScrollBars" />.</summary>
    public static readonly StyledProperty<bool> OverlayScrollBarsProperty =
        AvaloniaProperty.Register<HtmlControl, bool>(nameof(OverlayScrollBars));

    // The box that the wheel has moved the last time, or null for the container around the message
    private ScrollTarget? _wheelTarget;
    private long _wheelTime;
    private Point _wheelPlace;

    // The movement that was less than a pixel
    private Vector _scrollRemainder;

    // The scroll bar that the user holds, or null
    private ScrollbarPress? _scrollbarPress;
    private DispatcherTimer? _repetitionTimer;

    // Whether something else can be under the mouse after the next layout, because the content of a
    // box moves.
    private bool _hasScrolledBox;

    // The movement of a finger only belongs to the control if the finger is on a box that can move.
    private readonly ScrollGestureRecognizer _touchRecognizer = new() { IsScrollInertiaEnabled = true };
    private Point _touchPlace;
    private int? _touchId;
    private ScrollTarget? _touchTarget;

    /// <summary>
    /// Whether the scroll bars of boxes in the message are on top of the content. They are thin
    /// lines then, until the mouse points at them. Otherwise, they have a place of their own beside
    /// the content, as in Chrome. This is the default.
    /// </summary>
    public bool OverlayScrollBars
    {
        get => GetValue(OverlayScrollBarsProperty);
        set => SetValue(OverlayScrollBarsProperty, value);
    }

    /// <summary>
    /// Scrolls the box under the mouse, unless the message around it has to move.
    /// </summary>
    /// <param name="e">The movement of the wheel.</param>
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);

        // With the Control key, an application usually changes the zoom.
        if (e.Handled || _loadedDocument is null || e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            return;
        }

        var steps = e.Delta;
        if (e.KeyModifiers is KeyModifiers.Shift && steps.X == 0)
        {
            steps = new Vector(steps.Y, 0);
        }

        var distance = steps * -WheelStep;
        var place = TopLevel.GetTopLevel(this) is { } window
            ? e.GetPosition(window)
            : default;
        var container = FindWheelContainer(e.GetPosition(this), place, distance);
        _wheelTime = Stopwatch.GetTimestamp();
        _wheelPlace = place;
        _wheelTarget = container is null
            ? null
            : new ScrollTarget(container.Box);
        if (container is null)
        {
            // The container around the message moves now.
            ChangeWindowMovement(null);
            return;
        }

        ScrollByUser(container, distance);
        WaitForSnap(container, distance);
        e.Handled = true;
    }

    private void StartTouch()
    {
        GestureRecognizers.Add(_touchRecognizer);
        ScrollGesture += OnTouchMoved;
        ScrollGestureEnded += OnTouchEnded;
    }

    // The recognizer starts before the first movement, so it has to know whether there is anything
    // to scroll.
    private void PrepareTouch(PointerPressedEventArgs e)
    {
        _touchPlace = e.GetPosition(this);
        var container = e.Pointer.Type is PointerType.Mouse
            ? null
            : FindContainer(_touchPlace);
        _touchRecognizer.CanHorizontallyScroll = container?.AllowsUser(true) is true;
        _touchRecognizer.CanVerticallyScroll = container?.AllowsUser(false) is true;
    }

    private void OnTouchMoved(object? sender, ScrollGestureEventArgs e)
    {
        if (e.Handled || e.Source != this || CurrentPage is not { } page)
        {
            return;
        }

        if (_touchId != e.Id)
        {
            _touchId = e.Id;
            _hasTouchedHorizontally = false;
            _hasTouchedVertically = false;
            _touchTarget = FindHit(_touchPlace) is { } hit && FindMovableContainer(hit.Node, e.Delta) is { } movable
                ? new ScrollTarget(movable.Box)
                : null;
        }

        if (_touchTarget is { } target && page.Scrollers.Find(target) is { } container)
        {
            ScrollByUser(container, e.Delta);
            _hasTouchedHorizontally |= e.Delta.X != 0;
            _hasTouchedVertically |= e.Delta.Y != 0;
            e.Handled = true;
        }
    }

    private ScrollContainer? FindContainer(Point point)
    {
        return FindHit(point) is { } hit
            ? CurrentPage?.Scrollers.FindAround(hit.Node)
            : null;
    }

    private ScrollContainer? FindWheelContainer(Point point, Point windowPlace, Vector distance)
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
    private ScrollContainer? FindMovableContainer(LayoutNode? node, Vector distance)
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
    private void ScrollByUser(ScrollContainer container, Vector distance, bool isJump = false)
    {
        if (_loadedDocument is null)
        {
            return;
        }

        StopMovement(container.Box);
        _loadedDocument.ScrollMarks.Release(container.Box);
        var exactDistance = (distance * GetScaling()) + _scrollRemainder;
        var pixels = new Vector(Math.Round(exactDistance.X), Math.Round(exactDistance.Y));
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
    private Rect ShowInBoxes(LayoutNode? node, Rect area, double margin)
    {
        if (CurrentPage is not { } page)
        {
            return area;
        }

        var movement = new ScrollMovement(
            FindPageArea(area),
            ScrollPlacement.Nearest,
            ScrollPlacement.Nearest,
            LayoutUnit.FromPixels(margin * GetScaling()));
        movement.MoveAll(page.Scrollers, node);
        if (node is not null)
        {
            PinMarks(node);
        }

        return MoveBoxes(movement);
    }

    private Rect MoveBoxes(ScrollMovement movement)
    {
        foreach (var step in movement.Steps)
        {
            _loadedDocument?.ChangeSnapTargets(step.Box, step.Targets);
            MoveTo(step.Box, step.Position, step.IsSmooth);
        }

        return FindBounds(movement.Area);
    }

    private PhysicalRect FindPageArea(Rect area)
    {
        var end = FindPlace(area.BottomRight);
        var start = FindPlace(area.TopLeft);
        return new PhysicalRect(start, new PhysicalSize(end.Left - start.Left, end.Top - start.Top));
    }

    // Scrolls the box with the focus, or the one where the user has clicked. The result is false if
    // the container around the message has to do this.
    private protected bool ScrollBoxWithKey(LayoutNode? node, Key key, bool isBackward)
    {
        const double Everything = 1e7;
        var direction = FindScrollDirection(key, isBackward);
        if (direction == default || FindMovableContainer(node, direction) is not { } container)
        {
            return false;
        }

        var step = key switch
        {
            Key.Up or Key.Down or Key.Left or Key.Right => LineStep,
            Key.Home or Key.End => Everything,
            _ => FindPageStep(container, false),
        };
        var isJump = key is Key.Home or Key.End;
        if (!MoveToSnap(container, CreateKeyStrategy(container, key, direction), isJump))
        {
            ScrollByUser(container, direction * step, isJump);
        }

        return true;
    }

    private static Vector FindScrollDirection(Key key, bool isBackward)
    {
        return key switch
        {
            Key.Space when isBackward => new Vector(0, -1),
            Key.Space => new Vector(0, 1),
            _ when isBackward => default,
            Key.Up or Key.PageUp or Key.Home => new Vector(0, -1),
            Key.Down or Key.PageDown or Key.End => new Vector(0, 1),
            Key.Left => new Vector(-1, 0),
            Key.Right => new Vector(1, 0),
            _ => default,
        };
    }

    private double FindPageStep(ScrollContainer container, bool isHorizontal)
    {
        var size = container.State.PreferredArea.Size;
        var length = isHorizontal
            ? size.Width
            : size.Height;
        return Math.Max(1, length.ToDouble() * PageShare / GetScaling());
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
    private bool PressScrollbar(PointerPressedEventArgs e, ScrollbarHit hit)
    {
        var properties = e.GetCurrentPoint(this).Properties;
        var centersThumb = hit.Part is ScrollbarPart.Thumb or ScrollbarPart.BackTrack or ScrollbarPart.ForwardTrack
            && (properties.IsMiddleButtonPressed || e.KeyModifiers is KeyModifiers.Shift);
        if (!properties.IsLeftButtonPressed && !centersThumb)
        {
            return false;
        }

        Focus(NavigationMethod.Pointer);
        _scrollbarPress = new ScrollbarPress(hit, FindPagePoint(e.GetPosition(this)), centersThumb);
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

    private DispatcherTimer CreateRepetitionTimer()
    {
        var timer = new DispatcherTimer();
        timer.Tick += (_, _) =>
        {
            timer.Interval = NextRepetition;
            RepeatScrollbarStep();
        };
        return timer;
    }

    private void ContinueScrollbarPress(ScrollbarPress press, Point point)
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
            ? new Vector(distance, 0)
            : new Vector(0, distance);
        ScrollByUser(container, movement);
    }

    // Scrolls the box in which the user has started a selection if the mouse is outside of it. The
    // result is false if this is not possible.
    private bool ScrollSelectedBox(Point point)
    {
        if (FindSelectedContainer(point, out var excess) is not { } container)
        {
            return false;
        }

        ScrollByUser(container, excess, true);
        return true;
    }

    // The innermost box around the start of the selection that can move toward the mouse
    private ScrollContainer? FindSelectedContainer(Point point, out Vector excess)
    {
        excess = default;
        if (CurrentPage is not { } page || _loadedDocument is not { } loadedDocument || loadedDocument.Document.Selection.Anchor?.Node is not { } start)
        {
            return null;
        }

        for (var container = page.Scrollers.FindAround(page.Text.FindBox(start)); container is not null; container = page.Scrollers.FindOuter(container))
        {
            var area = FindBounds(container.VisibleArea);
            excess = new Vector(FindExcess(point.X - area.Left, area.Width), FindExcess(point.Y - area.Top, area.Height));
            var step = new PhysicalOffset(LayoutUnit.FromPixels(Math.Sign(excess.X)), LayoutUnit.FromPixels(Math.Sign(excess.Y)));
            if (container.LimitForUser(loadedDocument.FindScrollPosition(container.Box), step) != default)
            {
                return container;
            }
        }

        return null;
    }

    private Vector2 FindPagePoint(Point point)
    {
        var scaling = GetScaling();
        return new Vector2((float)(point.X * scaling), (float)(point.Y * scaling));
    }
}
