using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Snapping;
using HyperText.Layout.Styles;
using HyperText.Style.Values;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Html;

// Boxes in the message whose content stops at certain areas, and the smooth movement to a place in
// a box or in the whole message
public abstract partial class HtmlController
{
    // The wheel moves the content step by step, so it only looks for the final place after the last
    // step.
    private static readonly TimeSpan SnapPause = TimeSpan.FromMilliseconds(200);

    // The boxes whose content currently moves to a place
    private readonly Dictionary<ScrollTarget, SmoothMovement> _movements = [];

    // The movement of the whole message, in the coordinates of the container around it
    private SmoothMovement? _windowMovement;
    private bool _isMovementRequested;

    // The box that the wheel has moved, and the last step
    private ControllerTimer? _snapTimer;
    private ScrollTarget _snapTarget;
    private PhysicalOffset _snapStep;

    // The directions in which a finger has moved the content
    private bool _hasTouchedHorizontally;
    private bool _hasTouchedVertically;

    // Moves the content of a box to the best place. The result is false if the box does not have
    // such places, or if none fits. The styles only depend on the direction if this is not a jump
    // to a certain place.
    private bool MoveToSnap(ScrollContainer container, SnapStrategy strategy, bool isJump)
    {
        if (_loadedDocument is not { } loadedDocument || loadedDocument.FindSnaps(container.Box) is not { Areas.IsEmpty: false } snaps)
        {
            return false;
        }

        var result = snaps.Find(strategy);
        loadedDocument.ChangeSnapTargets(container.Box, result.Targets);
        if (result.Position is not { } end)
        {
            return false;
        }

        loadedDocument.ScrollMarks.Release(container.Box);
        var position = loadedDocument.FindScrollPosition(container.Box);
        var distance = container.LimitForUser(position, end - position);
        if (!isJump)
        {
            loadedDocument.RememberDirection(container.Box, distance);
        }

        MoveTo(container.Box, position + distance, true);
        return true;
    }

    // While the user moves the content, the area at which it would stop already counts as the
    // current one.
    private void UpdateSnapTargets(LayoutBox box)
    {
        if (_loadedDocument is { } loadedDocument && loadedDocument.FindSnaps(box) is { Areas.IsEmpty: false } snaps)
        {
            loadedDocument.ChangeSnapTargets(box, snaps.Find(new EndSnapStrategy(loadedDocument.FindScrollPosition(box), true, true)).Targets);
        }
    }

    // The strategy for a key that scrolls a box. The direction consists of the numbers -1, 0 and 1.
    private SnapStrategy CreateKeyStrategy(ScrollContainer container, InputKey key, ViewVector direction)
    {
        var position = FindFinalPosition(container.Box);
        var offset = new PhysicalOffset(LayoutUnit.FromPixels(direction.X), LayoutUnit.FromPixels(direction.Y));
        switch (key)
        {
            case InputKey.Up:
            case InputKey.Down:
            case InputKey.Left:
            case InputKey.Right:
                var step = LineStep * Host.Scaling;
                return new DirectionSnapStrategy(position, new PhysicalOffset(LayoutUnit.FromPixels(direction.X * step), LayoutUnit.FromPixels(direction.Y * step)));
            case InputKey.Home:
                return new EndSnapStrategy(container.State.Minimum, false, true);
            case InputKey.End:
                return new EndSnapStrategy(container.State.Maximum, false, true);
            case InputKey.Space:
            case InputKey.PageUp:
            case InputKey.PageDown:
                return DirectionSnapStrategy.CreateForPage(position, offset, container.State.PreferredArea.Size);
            default:
                throw new ArgumentException($"The key {key} does not scroll.", nameof(key));
        }
    }

    // After the last step of the wheel, the content moves on to the next area in the same
    // direction.
    private void WaitForSnap(ScrollContainer container, ViewVector distance)
    {
        if (container.State.Snaps is null)
        {
            return;
        }

        var scaling = Host.Scaling;
        _snapTarget = new ScrollTarget(container.Box);
        _snapStep = new PhysicalOffset(LayoutUnit.FromPixels(distance.X * scaling), LayoutUnit.FromPixels(distance.Y * scaling));
        _snapTimer ??= CreateSnapTimer();
        _snapTimer.Stop();
        _snapTimer.Start();
    }

    private ControllerTimer CreateSnapTimer()
    {
        var timer = Host.CreateTimer(SnapPause);
        timer.Tick += () =>
        {
            timer.Stop();
            if (CurrentPage?.Scrollers.Find(_snapTarget) is { } container)
            {
                MoveToSnap(container, new DirectionSnapStrategy(FindFinalPosition(container.Box), _snapStep), false);
            }
        };
        return timer;
    }

    // The user has let go of the content or of the thumb, so the content moves to the closest
    // place.
    private void EndUserMovement(ScrollTarget? target, bool isHorizontal, bool isVertical)
    {
        if (target is { } box && CurrentPage?.Scrollers.Find(box) is { } container && _loadedDocument is { } loadedDocument)
        {
            MoveToSnap(container, new EndSnapStrategy(loadedDocument.FindScrollPosition(container.Box), isHorizontal, isVertical), true);
        }
    }

    // The user has lifted the finger, and the content does not move on anymore.
    internal void EndTouch(int id)
    {
        if (id == _touchId)
        {
            EndUserMovement(_touchTarget, _hasTouchedHorizontally, _hasTouchedVertically);
        }
    }

    // Where the content of a box will be after the current movement
    private PhysicalOffset FindFinalPosition(LayoutBox box)
    {
        return _movements.TryGetValue(new ScrollTarget(box), out var movement)
            ? movement.End
            : _loadedDocument!.FindScrollPosition(box);
    }

    // Moves the content of a box to a position, smoothly if possible.
    private void MoveTo(LayoutBox box, PhysicalOffset position, bool isSmooth)
    {
        var target = new ScrollTarget(box);
        if (!isSmooth || !PlayAnimations || _loadedDocument is not { } loadedDocument)
        {
            RemoveMovement(target);
            ScrollBox(box, position);
            return;
        }

        if (_movements.TryGetValue(target, out var movement) && movement.End == position)
        {
            return;
        }

        var start = loadedDocument.FindScrollPosition(box);
        if (start == position)
        {
            RemoveMovement(target);
            return;
        }

        _movements[target] = new SmoothMovement(start, position, Clock);
        loadedDocument.ScrollMarks.ChangeDestination(target, position);
        RequestMovement();
    }

    private void RemoveMovement(ScrollTarget target)
    {
        _movements.Remove(target);
        ScrollMarks?.ChangeDestination(target, null);
    }

    // Changes where the whole message moves. The place in the message is that of the upper edge of
    // the visible part after the movement.
    private void ChangeWindowMovement(SmoothMovement? movement, double top = 0)
    {
        _windowMovement = movement;
        if (FindRootBox() is not { } root)
        {
            return;
        }

        PhysicalOffset? destination = movement is null
            ? null
            : new PhysicalOffset(LayoutUnit.Zero, LayoutUnit.FromPixels(Math.Max(0, top) * Host.Scaling));
        ScrollMarks?.ChangeDestination(new ScrollTarget(root), destination);
    }

    private void RequestMovement()
    {
        if (!_isMovementRequested && Host.IsInWindow)
        {
            _isMovementRequested = true;
            Host.RequestFrame(ContinueMovements);
        }
    }

    private void ContinueMovements()
    {
        _isMovementRequested = false;
        foreach (var (target, movement) in _movements.ToArray())
        {
            var isFinished = movement.IsFinished;
            if (isFinished)
            {
                RemoveMovement(target);
            }

            if (CurrentPage?.Scrollers.Find(target) is { } container)
            {
                ScrollBox(container.Box, movement.FindPosition());
            }
            else
            {
                RemoveMovement(target);
            }
        }

        if (_windowMovement is { } windowMovement)
        {
            if (windowMovement.IsFinished)
            {
                ChangeWindowMovement(null);
            }

            MoveWindow(windowMovement.FindPosition().Top.ToDouble());
        }

        if (_movements.Count > 0 || _windowMovement is not null)
        {
            RequestMovement();
        }
    }

    // The user does something else now.
    private void StopMovement(LayoutBox box)
    {
        RemoveMovement(new ScrollTarget(box));
        ChangeWindowMovement(null);
    }

    private void StopMovements()
    {
        foreach (var target in _movements.Keys)
        {
            ScrollMarks?.ChangeDestination(target, null);
        }

        _movements.Clear();
        ChangeWindowMovement(null);
        _snapTimer?.Stop();
    }

    // Makes the target of a link visible.
    private void ShowTarget(Element target, PhysicalRect place)
    {
        if (CurrentPage is not { } page || page.Text.FindBox(target) is not { } node)
        {
            return;
        }

        var verticalPlacement = ScrollPlacements.FindForLink(node.Style, false);
        var movement = new ScrollMovement(
            place.Expand(ScrollPlacements.FindMargins(node.Style)),
            ScrollPlacements.FindForLink(node.Style, true),
            verticalPlacement,
            LayoutUnit.Zero);
        movement.MoveAll(page.Scrollers, ScrollContainers.FindContainingNode(node));
        PinMarks(node);
        ShowInWindow(MoveBoxes(movement), verticalPlacement);
        if (_loadedDocument is { ScrollMarks.Lists.Count: > 0 })
        {
            UpdateScrolledPage();
        }
    }

    // Moves the message in the container around it.
    private void ShowInWindow(ViewRect area, ScrollPlacement placement)
    {
        if (Host.FindScrollArea(ScrollAxis.Vertical) is not { } scroller || CurrentPage?.Tree is not { } tree || tree.Document.DocumentElement is not { } root)
        {
            ShowArea(area.WithHeight(Math.Min(area.Height, 1)));
            return;
        }

        var height = scroller.ViewportSize.Height;
        var style = tree.Engine.GetStyle(root).Style.Scroll;
        var visibleHeight = LayoutUnit.FromPixels(height * Host.Scaling);
        var top = FindPadding(style.ScrollPaddingTop);
        var bottom = height - FindPadding(style.ScrollPaddingBottom);
        switch (placement)
        {
            case ScrollPlacement.Nearest:
                ShowArea(area);
                break;
            case ScrollPlacement.Start:
                ScrollTo(area.Top - top, style.ScrollBehavior is CssValueKeyword.Smooth);
                break;
            case ScrollPlacement.Center:
                ScrollTo(area.Center.Y - ((top + bottom) / 2), style.ScrollBehavior is CssValueKeyword.Smooth);
                break;
            case ScrollPlacement.End:
                ScrollTo(area.Bottom - bottom, style.ScrollBehavior is CssValueKeyword.Smooth);
                break;
            default:
                throw new InvalidOperationException($"The placement {placement} is not defined.");
        }

        double FindPadding(StyleLength padding)
        {
            return padding.IsAuto
                ? 0
                : padding.ToLayoutUnit(visibleHeight).ToDouble() / Host.Scaling;
        }
    }
}
