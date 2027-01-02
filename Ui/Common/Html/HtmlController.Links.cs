using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Links;
using HyperText.Layout.Scrolling;
using HyperText.Painting.Pages;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Html;

// The mouse, and the links and other elements that react to a click
public abstract partial class HtmlController
{
    // The element that the user pressed. Moving away before the release cancels the activation.
    private Element? _pressedElement;

    // The innermost element that the user pressed the last time, even if a click on it does not
    // have an effect. The keys for scrolling relate to it.
    private protected Element? LastPressedElement { get; private set; }

    // Displays the URI of the link under the mouse, or continues what the user has started with a
    // button. The result is true if the event should end here.
    internal virtual bool MovePointer(PointerInput pointer)
    {
        ShowChanges();
        if (_scrollbarPress is { } press)
        {
            ContinueScrollbarPress(press, pointer.Position);
            return false;
        }

        if (ContinueFieldPress(pointer) || ContinueSelectionDrag(pointer))
        {
            return false;
        }

        if (_drag is not null)
        {
            ContinueDrag(pointer);
            return false;
        }

        Hover(pointer);
        return false;
    }

    // The mouse is outside the control now.
    internal void LeavePointer()
    {
        ClearHover();
    }

    // Another control uses the mouse now, so everything ends that the user has started with a
    // button.
    internal virtual void CancelPointer()
    {
        ChangeActiveTarget(null);
        _selectionPress = null;
        EndScrollbarPress();
        EndFieldPress();
        EndDrag();
    }

    // Remembers the link that the user presses, or starts a selection. The result is false if the
    // button does not have an effect.
    internal virtual bool PressPointer(PointerInput pointer)
    {
        ShowChanges();
        _pressedElement = null;
        _pressedAnimation = null;
        _isAnimationClick = false;
        _selectionPress = null;
        PrepareTouch(pointer);
        if (FindHit(pointer.Position) is not { } hit)
        {
            return false;
        }

        if (hit.Scrollbar is { } scrollbar)
        {
            return PressScrollbar(pointer, scrollbar);
        }

        if (!pointer.IsLeftPressed)
        {
            return false;
        }

        Host.Focus(true);
        if (_isPageOutdated)
        {
            // The new focus has changed the document, or the host has done so as a reaction to it.
            if (FindHit(pointer.Position) is not { } currentHit)
            {
                return false;
            }

            hit = currentHit;
        }

        LastPressedElement = hit.Element;
        ChangeActiveTarget(CreateTarget(hit));
        if (PressPart(hit) || PressField(hit, pointer))
        {
            return true;
        }

        var animation = FindAnimation(hit);
        if (animation is not null && pointer.Modifiers is InputModifiers.Shift)
        {
            // Many animated images are links, so a normal click cannot stop them. This click
            // neither opens the link nor selects anything.
            _pressedAnimation = animation;
            _isAnimationClick = true;
            return true;
        }

        _pressedElement = ActivatesLinks(pointer.Modifiers)
            ? FindActiveElement(hit)
            : null;
        _pressedAnimation = _pressedElement is null
            ? animation
            : null;
        OnElementPressed(_pressedElement, hit.FindPosition());
        var isSingleClick = pointer is { ClickCount: 1, Modifiers: InputModifiers.None };
        if (_pressedElement is null && isSingleClick && IsSelected(pointer.Position))
        {
            _selectionPress = pointer;
        }
        else if (_pressedElement is null || (isSingleClick && AllowsSelection(_pressedElement)))
        {
            StartDrag(pointer);
        }

        return true;
    }

    // Activates the link that the user pressed, stops or plays an animated image, or ends a
    // selection. The result is false if the button does not have an effect.
    internal virtual bool ReleasePointer(PointerInput pointer)
    {
        ShowChanges();
        if (_scrollbarPress is not null)
        {
            EndScrollbarPress();
            return true;
        }

        ChangeActiveTarget(null);
        if (_pressedPart is not null)
        {
            var releasedHit = pointer.IsLeftReleased
                ? FindHit(pointer.Position)
                : null;
            ReleasePart(releasedHit);
            return true;
        }

        if (ReleaseField(pointer))
        {
            // The mouse can be at another place now, but nothing followed it while the user pressed
            // the field.
            Hover(pointer);
            return true;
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
        if (!pointer.IsLeftReleased || FindHit(pointer.Position) is not { } hit)
        {
            return false;
        }

        if (element is not null && FindActiveElement(hit) == element)
        {
            // The user can select the text of some elements.
            if (!AllowsSelection(element) || !HasSelection)
            {
                Activate(element);
            }

            return true;
        }

        if (animation is not null && (_isAnimationClick || !HasSelection) && FindAnimation(hit) == animation)
        {
            _animations.Toggle(animation);
            return true;
        }

        return false;
    }

    // The user pressed the mouse button. The result is true if this was on a form field that reacts
    // to it.
    private protected virtual bool PressField(PageHit hit, PointerInput pointer)
    {
        return false;
    }

    // The result is true if the user still presses a form field.
    private protected virtual bool ContinueFieldPress(PointerInput pointer)
    {
        return false;
    }

    // The result is true if the user has pressed a form field before.
    private protected virtual bool ReleaseField(PointerInput pointer)
    {
        return false;
    }

    // Another control uses the mouse now.
    private protected virtual void EndFieldPress()
    {
    }

    // The user pressed the mouse button on a link or a similar element, or on something else if the
    // element is null.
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
    private protected virtual bool ActivatesLinks(InputModifiers modifiers)
    {
        return true;
    }

    // The absolute URI, or something such as "#news" for a place in the message. If the URI is not
    // valid, the user should still see what the message contains.
    private protected static string GetUri(Element link)
    {
        var text = InnerLinks.FindUriText(link) ?? "";
        return InnerLinks.FindFragment(link, text) is { } fragment
            ? $"#{fragment}"
            : link.Document.ResolveUri(text)?.Href ?? text;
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

    // Does what the user expects of a click on the element. The host opens all links, except for
    // those to another place in the message.
    private protected virtual void Activate(Element element)
    {
        if (InnerLinks.FindFragment(element, InnerLinks.FindUriText(element) ?? "") is not { } fragment)
        {
            LinkActivated?.Invoke(this, new LinkEventArgs(element, GetUri(element), element.TextContent?.Trim() ?? ""));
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
