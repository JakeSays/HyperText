using System.Collections.Immutable;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Painting.Pages;
using HyperText.Style.Selectors;

namespace HyperText.Controls.Html;

// What the mouse points at: the URI of a link, the shape of the pointer, and the states ":hover"
// and ":active" of style sheets
public abstract partial class HtmlControl
{
    // The place of the mouse in the window, or null if it is outside of the control
    private Point? _mousePlace;
    private KeyModifiers _mouseModifiers;

    private PointerTarget? _hoveredTarget;

    // What the user presses, or null
    private PointerTarget? _activeTarget;

    // The place in the control that the shape of the pointer belongs to
    private protected Point HoverPoint { get; private set; }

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

    private void Hover(PointerEventArgs e)
    {
        _mousePlace = TopLevel.GetTopLevel(this) is { } window
            ? e.GetPosition(window)
            : null;
        _mouseModifiers = e.KeyModifiers;
        ShowHover(e.GetPosition(this));
    }

    // Something else can be under the mouse after the message has moved.
    private void RepeatHover()
    {
        if (_mousePlace is { } place && TopLevel.GetTopLevel(this)?.TranslatePoint(place, this) is { } point)
        {
            ShowHover(point);
        }
    }

    private void ShowHover(Point point)
    {
        HoverPoint = point;
        if (FindHit(point) is not { } hit)
        {
            HoveredLink = null;
            Cursor = null;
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
            Cursor = PageCursors.Create(StandardCursorType.Arrow);
            ChangeStates(CreateTarget(hit), _activeTarget);
            return;
        }

        var link = FindLink(hit);
        HoveredLink = link is null
            ? null
            : GetUri(link);
        Cursor = FindCursor(hit, _mouseModifiers);
        ChangeStates(CreateTarget(hit), _activeTarget);
    }

    private void ClearHover()
    {
        _mousePlace = null;
        HoveredLink = null;
        Cursor = null;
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
