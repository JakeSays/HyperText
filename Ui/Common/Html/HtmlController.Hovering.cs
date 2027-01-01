using System.Collections.Immutable;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Painting.Pages;
using HyperText.Style.Selectors;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Html;

// What the mouse points at: the URI of a link, the shape of the pointer, and the states ":hover"
// and ":active" of style sheets
internal abstract partial class HtmlController
{
    // The place of the mouse in the window, or null if it is outside the control
    private ViewPoint? _mousePlace;
    private InputModifiers _mouseModifiers;

    private PointerTarget? _hoveredTarget;

    // What the user presses, or null
    private PointerTarget? _activeTarget;

    // The place in the control that the shape of the pointer belongs to
    private protected ViewPoint HoverPoint { get; private set; }

    // The upper arrow of a field for numbers increases the number. In vertical text, this is the
    // right one. The place is on one of the two.
    private protected static bool IsAtIncrease(PageHit hit)
    {
        var size = hit.Box.Size;
        return hit.Node.Style.Direction.IsHorizontal
            ? hit.Point.Y < size.Height.ToSingle() / 2
            : hit.Point.X >= size.Width.ToSingle() / 2;
    }

    private static PointerTarget? CreateTarget(PageHit hit)
    {
        if (hit.Element is not { } element)
        {
            return null;
        }

        var parts = ImmutableArray.CreateBuilder<string>();
        for (var node = hit.Node; node is LayoutText or { PseudoElement: not null }; node = node.Parent)
        {
            if (node is LayoutContainer { PartName: { } name })
            {
                parts.Add(name);
            }
        }

        var isAtIncrease = parts is [PartNames.SpinButton, ..] && IsAtIncrease(hit);
        return new PointerTarget(element, parts.DrainToImmutable(), isAtIncrease);
    }

    private void Hover(PointerInput pointer)
    {
        _mousePlace = Host.IsInWindow
            ? pointer.WindowPosition
            : null;
        _mouseModifiers = pointer.Modifiers;
        ShowHover(pointer.Position);
    }

    // Something else can be under the mouse after the message has moved.
    private void RepeatHover()
    {
        if (_mousePlace is { } place && Host.ConvertFromWindow(place) is { } point)
        {
            ShowHover(point);
        }
    }

    private void ShowHover(ViewPoint point)
    {
        HoverPoint = point;
        if (FindHit(point) is not { } hit)
        {
            HoveredLink = null;
            Host.ShowPointer(null);
            ChangeStates(null, _activeTarget);
            ShowScrollbarHover(null);
            ShowHoveredPart(null);
            return;
        }

        ShowScrollbarHover(hit.Scrollbar);
        ShowHoveredPart(hit);
        if (hit.Scrollbar is not null)
        {
            HoveredLink = null;
            Host.ShowPointer(PointerShape.Default);
            ChangeStates(CreateTarget(hit), _activeTarget);
            return;
        }

        var link = FindLink(hit);
        HoveredLink = link is null
            ? null
            : GetUri(link);
        ShowPointer(hit, _mouseModifiers);
        ChangeStates(CreateTarget(hit), _activeTarget);
    }

    private void ClearHover()
    {
        _mousePlace = null;
        HoveredLink = null;
        Host.ShowPointer(null);
        ChangeStates(null, _activeTarget);
        ShowHoveredPart(null);
        if (_scrollbarPress is null)
        {
            ShowScrollbarHover(null);
        }
    }

    // The user presses an element with the keyboard, or releases it if it is null.
    private protected void ChangeActiveElement(Element? element)
    {
        var target = element is null
            ? null
            : new PointerTarget(element);
        ChangeActiveTarget(target);
    }

    private protected void ChangeActiveTarget(PointerTarget? target)
    {
        ChangeStates(_hoveredTarget, target);
    }

    private void ChangeStates(PointerTarget? hoveredTarget, PointerTarget? activeTarget)
    {
        if (Equals(hoveredTarget, _hoveredTarget) && Equals(activeTarget, _activeTarget))
        {
            return;
        }

        _hoveredTarget = hoveredTarget;
        _activeTarget = activeTarget;
        if (_loadedDocument is { } loadedDocument)
        {
            ShowStates(loadedDocument, loadedDocument.Styles.ChangePointerTargets(hoveredTarget, activeTarget));
        }
    }

    // The user has opened a link to this element. It is null for a place that does not belong to
    // one.
    private void ChangeTarget(Element? target)
    {
        if (_loadedDocument is { } loadedDocument)
        {
            loadedDocument.Styles.ChangeTarget(target);
            ShowStates(loadedDocument, false);
        }
    }

    // Draws the page again if the user has changed a style, or if the theme draws a field in
    // another way.
    private void ShowStates(LoadedDocument loadedDocument, bool hasNewLook)
    {
        if (hasNewLook)
        {
            loadedDocument.ApplyChanges();
        }

        if (hasNewLook || loadedDocument.Styles.HasPendingChanges)
        {
            UpdatePage();
        }
    }
}
