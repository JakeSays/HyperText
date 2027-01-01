using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.ScrollMarks;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Snapping;
using HyperText.Painting.Pages;
using HyperText.Painting.ScrollMarks;
using HyperText.Style;
using HyperText.Style.Selectors;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Html;

// The scroll buttons and scroll marks that a style sheet defines for boxes in the message, or for
// the message itself
internal abstract partial class HtmlController
{
    // The button or mark that the user presses. Moving away before the release cancels the
    // activation.
    private StyleTarget? _pressedPart;

    private protected ScrollMarkStore? ScrollMarks => _loadedDocument?.ScrollMarks;

    // Shows which button or mark is under the mouse.
    private void ShowHoveredPart(PageHit? hit)
    {
        if (_loadedDocument is not { } loadedDocument)
        {
            return;
        }

        StyleTarget? part = null;
        StyleTarget? group = null;
        if (hit is { Scrollbar: null, Node: var node })
        {
            part = ScrollMarkTargets.FindPart(node);
            group = ScrollMarkTargets.FindGroup(node);
        }

        ShowStates(loadedDocument, loadedDocument.Styles.ChangePointerParts(part, group, _pressedPart));
    }

    // The result is true if a button or mark is at this place.
    private bool PressPart(PageHit hit)
    {
        if (ScrollMarkTargets.FindPart(hit.Node) is not { } part)
        {
            return false;
        }

        _pressedPart = part;
        ShowHoveredPart(hit);
        if (!IsDisabled(part))
        {
            FocusPart(part, false);
        }

        return true;
    }

    // The user has let go of the mouse button. The hit is null if this happened outside the
    // message, or with another button.
    private void ReleasePart(PageHit? hit)
    {
        var part = _pressedPart;
        _pressedPart = null;
        ShowHoveredPart(hit);
        if (part is { } target && hit is { } place && ScrollMarkTargets.FindPart(place.Node) == target)
        {
            ActivatePart(target, false);
        }
    }

    private protected bool IsDisabled(StyleTarget part)
    {
        return _loadedDocument is { } loadedDocument && (loadedDocument.Styles.FindPartState(part) & PartState.Disabled) != 0;
    }

    // Does what the user expects of a click on a button or mark.
    private protected void ActivatePart(StyleTarget part, bool isKeyboard)
    {
        if (ScrollMarks is not { } marks || IsDisabled(part))
        {
            return;
        }

        if (marks.FindButton(part) is { } button)
        {
            if (marks.Focus is not { } focus || focus.Part != part)
            {
                FocusPart(part, isKeyboard);
            }

            ScrollByPage(button);
        }
        else if (marks.FindList(part) is { } list && list.Find(part) is { } mark)
        {
            // As in Chrome, a click only makes the mark itself visible, and the keyboard also
            // respects the places at which the group stops.
            ActivateMark(list, mark, isKeyboard);
        }
    }

    // Activates the mark before or after the current one of a group. The arrow shows the direction
    // on the screen. The result is false for a scroll button.
    private protected bool ActivateNeighbor(StyleTarget part, InputKey arrow)
    {
        if (ScrollMarks is not { } marks || marks.FindList(part) is not { Owner: { } owner } list)
        {
            return false;
        }

        var isHorizontal = arrow is InputKey.Left or InputKey.Right;
        var isForward = arrow is InputKey.Right or InputKey.Down != owner.Style.Direction.IsReversed(isHorizontal);
        var distance = isForward
            ? 1
            : -1;
        if (list.FindNeighbor(marks.GetSelection(list.Key).Mark ?? part, distance) is { } mark)
        {
            ActivateMark(list, mark, true);
        }

        return true;
    }

    private void ScrollByPage(ScrollButton button)
    {
        if (button.Owner is not { } box)
        {
            return;
        }

        if (box.IsDocumentElement)
        {
            ScrollWindowByPage(button.Direction, HasSmoothScrolling(box));
        }
        else if (CurrentPage?.Scrollers.Find(new ScrollTarget(box)) is { } container)
        {
            var position = FindFinalPosition(container.Box);
            var pageSize = container.State.PreferredArea.Size;
            var end = position + DirectionSnapStrategy.FindPageStep(button.Direction, pageSize);
            var strategy = DirectionSnapStrategy.CreateForPage(position, button.Direction, pageSize);
            if (_loadedDocument?.FindSnaps(container.Box)?.Find(strategy) is { Position: { } snapPosition } snap)
            {
                end = snapPosition;
                _loadedDocument.ChangeSnapTargets(container.Box, snap.Targets);
            }

            ScrollMarks?.Release(container.Box);
            MoveTo(container.Box, container.State.Limit(end), HasSmoothScrolling(container.Box));
        }
    }

    // Moves the message in the container around it, which does not belong to the message.
    private void ScrollWindowByPage(PhysicalOffset direction, bool isSmooth)
    {
        if (!direction.Left.IsZero)
        {
            var scroller = Host.FindScrollArea(ScrollAxis.Horizontal);
            scroller?.MoveBy(new ViewVector((scroller?.ViewportSize.Width ?? 0) * PageShare * direction.Left.ToDouble(), 0));
            return;
        }

        if (Host.FindScrollArea(ScrollAxis.Vertical) is { } verticalScroller && FindVisibleArea() is { } visibleArea)
        {
            if (FindRootBox() is { } root)
            {
                ScrollMarks?.Release(root);
            }

            ScrollTo(visibleArea.Top + (verticalScroller.ViewportSize.Height * PageShare * direction.Top.ToDouble()), isSmooth);
        }
    }

    private static bool HasSmoothScrolling(LayoutBox box)
    {
        return box.Style.Scroll.ScrollBehavior is CssValueKeyword.Smooth;
    }

    // Shows what a mark stands for. The mark is the current one until the user scrolls.
    private void ActivateMark(ScrollMarkList list, ScrollMark mark, bool isKeyboard)
    {
        if (CurrentPage is not { } page
            || _loadedDocument is not { } loadedDocument
            || list.Owner is not { } owner
            || mark is not { Destination: { } destination, DestinationStyle: { } style }
            || ScrollMarkTargets.FindArea(page, destination, mark.ColumnIndex) is not { } area)
        {
            return;
        }

        var verticalPlacement = ScrollPlacements.FindForMark(style, false);
        var movement = new ScrollMovement(
            area.Expand(ScrollPlacements.FindMargins(style)),
            ScrollPlacements.FindForMark(style, true),
            verticalPlacement,
            LayoutUnit.Zero);
        var start = destination == owner
            ? destination
            : ScrollContainers.FindContainingNode(destination);
        loadedDocument.ScrollMarks.Pin(list, mark, isKeyboard);
        if (owner.IsDocumentElement)
        {
            movement.MoveAll(page.Scrollers, start);
            ShowInWindow(MoveBoxes(movement), verticalPlacement);
        }
        else
        {
            movement.MoveAll(page.Scrollers, start, owner);
            MoveBoxes(movement);
        }

        OnMarkActivated(mark.Target, list.HasTabs, isKeyboard);
        loadedDocument.ApplyChanges();
        UpdateScrolledPage();
    }

    // Something in the message becomes visible, for example the target of a link. The marks of the
    // boxes around it show this.
    private void PinMarks(LayoutNode target)
    {
        if (CurrentPage is not { } page || _loadedDocument is not { ScrollMarks: { Lists.Count: > 0 } marks } loadedDocument)
        {
            return;
        }

        var node = target;
        for (var container = page.Scrollers.FindAround(ScrollContainers.FindContainingNode(target)); container is not null; container = page.Scrollers.FindOuter(container))
        {
            PinMark(container.Box, node);
            node = container.Box;
        }

        if (FindRootBox() is { } root)
        {
            PinMark(root, node);
        }

        void PinMark(LayoutBox box, LayoutNode innerNode)
        {
            if (marks.Lists.Find(item => item.Owner == box) is not { } list)
            {
                return;
            }

            if (ScrollMarkTargets.FindMark(page, list, innerNode) is { } mark)
            {
                marks.Pin(list, mark, true);
            }
            else
            {
                marks.Release(box);
            }

            loadedDocument.ApplyChanges();
        }
    }

    private LayoutBox? FindRootBox()
    {
        return CurrentPage is { } page
            ? WindowScrolling.FindRootBox(page.Tree)
            : null;
    }

    // Starts the smooth movements in groups of marks that became necessary in the last layout.
    private void MoveMarkGroups()
    {
        if (ScrollMarks is not { SmoothSteps: { Count: > 0 } steps })
        {
            return;
        }

        var currentSteps = steps.ToArray();
        steps.Clear();
        foreach (var step in currentSteps)
        {
            _loadedDocument?.ChangeSnapTargets(step.Box, step.Targets);
            MoveTo(step.Box, step.Position, true);
        }
    }

    // The user has pressed or activated a button or mark, which gets the focus if the control
    // supports this.
    private protected virtual void FocusPart(StyleTarget part, bool isVisible)
    {
    }

    // The user has activated a mark, which works like the tab of a dialog or like a link.
    private protected virtual void OnMarkActivated(StyleTarget mark, bool isTab, bool isKeyboard)
    {
    }
}
