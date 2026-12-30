using Avalonia.Input;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Scrolling;
using HyperText.Painting.Pages;

namespace HyperText.Controls.Html;

// The mouse, and the links and other elements that react to a click
public abstract partial class HtmlControl
{
    // The element that the user pressed. Moving away before the release cancels the activation.
    private Element? _pressedElement;

    // The innermost element that the user pressed the last time, even if a click on it does not have an effect. The keys for scrolling relate to it.
    private protected Element? LastPressedElement { get; private set; }

    /// <summary>Displays the address of the link under the mouse, or continues a selection.</summary>
    /// <param name="e">The place of the mouse.</param>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        ShowChanges();
        if (_scrollbarPress is { } press)
        {
            ContinueScrollbarPress(press, e.GetPosition(this));
            return;
        }

        if (ContinueFieldPress(e) || ContinueSelectionDrag(e))
        {
            return;
        }

        if (_drag is not null)
        {
            ContinueDrag(e);
            return;
        }

        Hover(e);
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
        ShowChanges();
        _pressedElement = null;
        _pressedAnimation = null;
        _isAnimationClick = false;
        _selectionPress = null;
        PrepareTouch(e);
        if (FindHit(e.GetPosition(this)) is not { } hit)
        {
            return;
        }

        if (hit.Scrollbar is { } scrollbar)
        {
            e.Handled = PressScrollbar(e, scrollbar);
            return;
        }

        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        Focus(NavigationMethod.Pointer);
        if (_isPageOutdated)
        {
            // The new focus has changed the document, or the host has done so as a reaction to it.
            if (FindHit(e.GetPosition(this)) is not { } currentHit)
            {
                return;
            }

            hit = currentHit;
        }

        LastPressedElement = hit.Element;
        ChangeActiveTarget(CreateTarget(hit));
        if (PressPart(hit) || PressField(hit, e))
        {
            e.Handled = true;
            return;
        }

        var animation = FindAnimation(hit);
        if (animation is not null && e.KeyModifiers is KeyModifiers.Shift)
        {
            // Many animated images are links, so a normal click cannot stop them. This click neither opens the link nor selects anything.
            _pressedAnimation = animation;
            _isAnimationClick = true;
            e.Handled = true;
            return;
        }

        _pressedElement = ActivatesLinks(e.KeyModifiers)
            ? FindActiveElement(hit)
            : null;
        _pressedAnimation = _pressedElement is null
            ? animation
            : null;
        OnElementPressed(_pressedElement, hit.FindPosition());
        var isSingleClick = e is { ClickCount: 1, KeyModifiers: KeyModifiers.None };
        if (_pressedElement is null && isSingleClick && IsSelected(e.GetPosition(this)))
        {
            _selectionPress = e;
        }
        else if (_pressedElement is null || (isSingleClick && AllowsSelection(_pressedElement)))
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
        ShowChanges();
        if (_scrollbarPress is not null)
        {
            EndScrollbarPress();
            e.Handled = true;
            return;
        }

        ChangeActiveTarget(null);
        if (_pressedPart is not null)
        {
            var releasedHit = e.InitialPressMouseButton is MouseButton.Left
                ? FindHit(e.GetPosition(this))
                : null;
            ReleasePart(releasedHit);
            e.Handled = true;
            return;
        }

        if (ReleaseField(e))
        {
            // The mouse can be at another place now, but nothing followed it while the user pressed the field.
            Hover(e);
            e.Handled = true;
            return;
        }

        if (_selectionPress is { } press)
        {
            _selectionPress = null;
            CompleteSelectionClick(press);
        }

        EndDrag();
        var element = _pressedElement;
        var animation = _pressedAnimation;
        _pressedElement = null;
        _pressedAnimation = null;
        if (e.InitialPressMouseButton is not MouseButton.Left || FindHit(e.GetPosition(this)) is not { } hit)
        {
            return;
        }

        if (element is not null && FindActiveElement(hit) == element)
        {
            // The user can select the text of some elements.
            e.Handled = true;
            if (!AllowsSelection(element) || !HasSelection)
            {
                Activate(element);
            }
        }
        else if (animation is not null && (_isAnimationClick || !HasSelection) && FindAnimation(hit) == animation)
        {
            e.Handled = true;
            _animations.Toggle(animation);
        }
    }

    // The user pressed the mouse button. The result tells whether this was on a form field that reacts to it.
    private protected virtual bool PressField(PageHit hit, PointerPressedEventArgs e)
    {
        return false;
    }

    // The result tells whether the user still presses a form field.
    private protected virtual bool ContinueFieldPress(PointerEventArgs e)
    {
        return false;
    }

    // The result tells whether the user has pressed a form field before.
    private protected virtual bool ReleaseField(PointerReleasedEventArgs e)
    {
        return false;
    }

    // Another control uses the mouse now.
    private protected virtual void EndFieldPress()
    {
    }

    // The user pressed the mouse button on a link or a similar element, or on something else if the element is null.
    private protected virtual void OnElementPressed(Element? element, DomPosition? position)
    {
    }

    // The closest element around the place that reacts to a click, or null
    private protected virtual Element? FindActiveElement(PageHit hit)
    {
        return FindLink(hit);
    }

    // Whether the user can select text with the mouse if the selection starts in this element.
    private protected virtual bool AllowsSelection(Element pressedElement)
    {
        return false;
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
        var text = InnerLinks.FindAddressText(link) ?? "";
        return InnerLinks.FindFragment(link, text) is { } fragment
            ? $"#{fragment}"
            : link.Document.ResolveAddress(text)?.Href ?? text;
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
        while (node is not null && !IsLink(node))
        {
            node = node.GetComposedParent();
        }

        return (Element?)node;
    }

    private protected static bool IsLink(Node node)
    {
        return node is AnchorElement or AreaElement
            ? ((Element)node).HasAttribute(HtmlAttribute.Href)
            : node is SvgAnchorElement { Href: not "" };
    }

    // Does what the user expects of a click on the element. The host opens all links, except for those to another place in the message.
    private protected virtual void Activate(Element element)
    {
        if (InnerLinks.FindFragment(element, InnerLinks.FindAddressText(element) ?? "") is not { } fragment)
        {
            LinkActivated?.Invoke(this, new LinkEventArgs(element, GetAddress(element), element.TextContent?.Trim() ?? ""));
            return;
        }

        // The new style can move the target.
        var target = InnerLinks.FindTarget(element.Document, fragment);
        ChangeTarget(target as Element);
        if (target is Element hiddenTarget)
        {
            Reveal(hiddenTarget);
        }

        switch (target)
        {
            case Document document:
                ScrollTo(0);
                OnMoved(new DomPosition(document, 0));
                break;
            case Element visibleTarget when CreatePlaces()?.FindStart(visibleTarget) is { } place:
                ShowTarget(visibleTarget, place);
                OnMoved(DomPosition.GetBefore(visibleTarget));
                break;
        }
    }

    // The box that an element moves with
    private LayoutNode? FindSurroundingNode(Element element)
    {
        return CurrentPage?.Text.FindBox(element) is { } node
            ? ScrollContainers.FindContainingNode(node)
            : null;
    }

    // Displays the element if it is a part of closed details.
    private protected virtual void Reveal(Element target)
    {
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
}
