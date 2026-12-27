using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Dom.Svg;
using Std.Html.Painting.Pages;

namespace Std.Html.Controls.Messages;

// The mouse and the links
public abstract partial class MessageControl
{
    // The link that the user pressed. Moving away before the release cancels the activation.
    private Element? _pressedLink;

    /// <summary>Displays the address of the link under the mouse, or continues a selection.</summary>
    /// <param name="e">The place of the mouse.</param>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (ContinueSelectionDrag(e))
        {
            return;
        }

        if (_drag is not null)
        {
            ContinueDrag(e);
            return;
        }

        if (FindHit(e.GetPosition(this)) is not { } hit)
        {
            ClearHover();
            return;
        }

        var link = FindLink(hit);
        HoveredLink = link is null
            ? null
            : GetAddress(link);
        Cursor = FindCursor(hit, e.KeyModifiers);
    }

    /// <summary>Resets the link under the mouse.</summary>
    /// <param name="e">The place of the mouse.</param>
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        ClearHover();
    }

    /// <summary>Remembers the link that the user presses, or starts a selection.</summary>
    /// <param name="e">The place of the mouse and the button.</param>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        _pressedLink = null;
        _pressedAnimation = null;
        _selectionPress = null;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || FindHit(e.GetPosition(this)) is not { } hit)
        {
            return;
        }

        Focus(NavigationMethod.Pointer);
        _pressedLink = ActivatesLinks(e.KeyModifiers)
            ? FindLink(hit)
            : null;
        _pressedAnimation = _pressedLink is null
            ? FindAnimation(hit)
            : null;
        OnLinkPressed(_pressedLink, hit.FindPosition());
        var isSingleClick = e is { ClickCount: 1, KeyModifiers: KeyModifiers.None };
        if (_pressedLink is null && isSingleClick && IsSelected(e.GetPosition(this)))
        {
            _selectionPress = e;
        }
        else if (_pressedLink is null)
        {
            StartDrag(e);
        }

        e.Handled = true;
    }

    /// <summary>Activates the link that the user pressed, stops or plays an animated image, or ends a selection.</summary>
    /// <param name="e">The place of the mouse and the button.</param>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_selectionPress is { } press)
        {
            _selectionPress = null;
            CompleteSelectionClick(press);
        }

        EndDrag();
        var link = _pressedLink;
        var animation = _pressedAnimation;
        _pressedLink = null;
        _pressedAnimation = null;
        if (e.InitialPressMouseButton is not MouseButton.Left || FindHit(e.GetPosition(this)) is not { } hit)
        {
            return;
        }

        if (link is not null && FindLink(hit) == link)
        {
            e.Handled = true;
            Activate(link);
        }
        else if (animation is not null && !HasSelection && FindAnimation(hit) == animation)
        {
            e.Handled = true;
            _animations.Toggle(animation);
        }
    }

    // The user pressed the mouse button on a link, or on something else if the link is null.
    private protected virtual void OnLinkPressed(Element? link, DomPosition? position)
    {
    }

    // Whether a click opens a link, or only selects something.
    private protected virtual bool ActivatesLinks(KeyModifiers modifiers)
    {
        return true;
    }

    private protected virtual Cursor? FindCursor(PageHit hit, KeyModifiers modifiers)
    {
        return PageCursors.Find(hit);
    }

    // The absolute address, or something such as "#news" for a place in the message. If the address is not valid, the user should still see
    // what the message contains.
    private protected static string GetAddress(Element link)
    {
        var text = GetAddressText(link);
        return InnerLinks.FindFragment(link, text) is { } fragment
            ? $"#{fragment}"
            : link.Document.ResolveAddress(text)?.Href ?? text;
    }

    // The attribute of a link in an SVG image can have a prefix.
    private static string GetAddressText(Element link)
    {
        return link is SvgAnchorElement shape
            ? shape.Href
            : link.GetAttribute(HtmlAttribute.Href) ?? "";
    }

    private static Element? FindLink(PageHit hit)
    {
        return hit.Element is { } element
            ? FindLink(element)
            : null;
    }

    private static Element? FindLink(Element element)
    {
        Node? node = element;
        while (node is not null)
        {
            var isLink = node is AnchorElement or AreaElement
                ? ((Element)node).HasAttribute(HtmlAttribute.Href)
                : node is SvgAnchorElement { Href: not "" };
            if (isLink)
            {
                return (Element)node;
            }

            node = node.GetComposedParent();
        }

        return null;
    }

    // The host opens all links, except for those to another place in the message.
    private protected void Activate(Element link)
    {
        if (InnerLinks.FindFragment(link, GetAddressText(link)) is not { } fragment)
        {
            LinkActivated?.Invoke(this, new LinkEventArgs(link, GetAddress(link), link.TextContent?.Trim() ?? ""));
            return;
        }

        switch (InnerLinks.FindTarget(link.Document, fragment))
        {
            case Document document:
                ScrollTo(0);
                OnMoved(new DomPosition(document, 0));
                break;
            case Element element when CreatePlaces()?.FindStart(element) is { } place:
                ScrollTo(FindBounds(place).Top);
                OnMoved(DomPosition.GetBefore(element));
                break;
        }
    }

    // The user is at another place of the message now.
    private protected virtual void OnMoved(DomPosition position)
    {
    }

    private protected ElementPlaces? CreatePlaces()
    {
        return FindUpdatedPage() is { } page && CreateFinder() is { } finder
            ? new ElementPlaces(page, finder)
            : null;
    }

    // Moves a height of the message to the upper edge of the container.
    private void ScrollTo(double top)
    {
        if (this.FindAncestorOfType<ScrollViewer>() is { Content: Visual content } scroller && this.TranslatePoint(new Point(0, top), content) is { } point)
        {
            scroller.Offset = scroller.Offset.WithY(Math.Clamp(point.Y, 0, scroller.ScrollBarMaximum.Y));
        }
        else
        {
            this.BringIntoView(new Rect(0, top, 1, 1));
        }
    }

    private void ClearHover()
    {
        HoveredLink = null;
        Cursor = null;
    }
}
