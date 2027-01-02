using System;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Focus;
using HyperText.Layout.Boxes;
using HyperText.Style;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Viewer;

// Going through the links, scroll buttons and similar elements with the Tab key
internal sealed partial class ViewerController
{
    // Where the user clicked. The Tab key goes on to the next element after this place, also if the
    // document changes in the meantime.
    private DomRange? _focusStart;

    // The scroll button or mark that had the focus last. A button loses it if it does not have an
    // effect anymore, and the Tab key still continues there.
    private StyleTarget? _lastPart;

    public string? FocusedLink
    {
        get;
        private set
        {
            if (!Equals(field, value))
            {
                field = value;
                FocusedLinkChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public event EventHandler? FocusedLinkChanged;

    // The element that has the focus in the document, even if a click is the reason
    private Element? CurrentElement => Document?.FocusTarget;

    // The same element, but only if a ring around it shows the focus
    private Element? FocusedElement => Document is { HasFocus: true, IsFocusVisible: true } document
        ? document.FocusTarget
        : null;

    internal override StyleTarget? FocusedTarget
    {
        get
        {
            if (ScrollMarks?.Focus is { } focus)
            {
                return Document is { HasFocus: true } && focus.IsVisible
                    ? focus.Part
                    : null;
            }

            // For a screen reader, a field that the user has clicked also has the focus.
            var element = Document is { HasFocus: true }
                ? FocusedElement ?? CurrentField
                : null;
            return element is null
                ? null
                : new StyleTarget(element);
        }
    }

    private FocusStops Stops => new(InputEnabled);

    // Displays the ring around the current element.
    internal override void ReceiveFocus(FocusReason reason)
    {
        base.ReceiveFocus(reason);

        // For screen readers, an inner control has the focus in place of an element. The message is
        // active in both cases.
        if (Document is not { } document || reason is FocusReason.InnerElement)
        {
            return;
        }

        document.HasFocus = true;
        if (reason is FocusReason.Other)
        {
            ReportFocus();
            if (_fieldEditor is not null)
            {
                _fieldCaret.Restart();
            }

            return;
        }

        // The first stop is the control itself, so that the keys for scrolling work. In the other
        // direction, it is the last one.
        LeaveElement();
        if (reason is FocusReason.TabBackward)
        {
            MoveFocus(false);
        }
    }

    // Hides the ring around the current element.
    internal override void LoseFocus(FocusDestination destination)
    {
        base.LoseFocus(destination);
        if (destination is not FocusDestination.InnerElement && Document is { } document)
        {
            document.HasFocus = false;
            _spaceField = null;
            _fieldEditor?.Complete();
            _dateEditor?.Complete();
            _fieldCaret.Stop();
            ReportFocus();
        }
    }

    private protected override void OnDocumentChanged()
    {
        _focusStart = null;
        _lastPart = null;
        ForgetFields();
        Host.ScreenReader?.EndFocus();
        ConnectDocument();
        if (Document is { } document)
        {
            document.HasFocus = Host.IsFocused;
        }

        FocusedLink = null;
    }

    internal override bool CanFocus(StyleTarget target)
    {
        return target.PseudoElement is null
            ? Stops.IsStop(target.Element)
            : !IsDisabled(target);
    }

    // A screen reader moves the focus to an element.
    internal override void FocusTarget(StyleTarget target)
    {
        if (!Host.HasFocusInside)
        {
            Host.Focus(false);
        }

        SelectStop(target);
    }

    // A click on an element also makes it the current one, but does not display the ring.
    private protected override void OnElementPressed(Element? element, DomPosition? position)
    {
        LeaveElement();
        if (position is { } start)
        {
            RememberFocusStart(start);
        }

        if (element is not null and not LabelElement)
        {
            ChangeFocus(element, false);
            ReportFocus();
        }
    }

    // The Tab key continues at the place where the user is now.
    private protected override void OnMoved(DomPosition position)
    {
        LeaveElement();
        RememberFocusStart(position);
    }

    private void RememberFocusStart(DomPosition position)
    {
        _focusStart = position.Node.Document.CreateRange();
        _focusStart.SetStart(position.Node, position.Offset);
        _focusStart.Collapse(true);
    }

    private protected override void FocusPart(StyleTarget part, bool isVisible)
    {
        LeaveElement();
        if (ScrollMarks is { } marks)
        {
            _lastPart = part;
            marks.ChangeFocus(part, isVisible);
            UpdatePage();
        }
    }

    private protected override void OnMarkActivated(StyleTarget mark, bool isTab, bool isKeyboard)
    {
        if (!isTab)
        {
            // Like after the activation of a link in the message, the Tab key goes on to the
            // content.
            LeaveElement();
            RememberFocusStart(DomPosition.GetBefore(mark.Element));
        }
        else if (ScrollMarks?.Focus is not { } focus || focus.Part != mark)
        {
            FocusPart(mark, isKeyboard);
        }
    }

    // The box that the keys for scrolling relate to, or something in it. The focus decides, or else
    // the last click.
    private LayoutNode? FindScrollStart()
    {
        if (ScrollMarks?.Focus is { } focus)
        {
            return ScrollMarks.FindNode(focus.Part);
        }

        return (CurrentElement ?? LastPressedElement) is { } element
            ? CurrentPage?.Text.FindBox(element)
            : null;
    }

    private bool ProcessFocusKey(KeyInput keyInput)
    {
        switch (keyInput.Key)
        {
            case InputKey.Tab when keyInput.Modifiers is InputModifiers.None:
                return MoveFocus(true);
            case InputKey.Tab when keyInput.Modifiers is InputModifiers.Shift:
                if (FindCurrentStop() is null && _focusStart is null)
                {
                    // The control itself is the current stop, so the key goes back to the control
                    // before it.
                    return false;
                }

                MoveFocus(false);

                // The user goes backward through the parts of a date, too.
                UseDate(static editor => editor.MoveToLast());
                return true;
            case InputKey.Enter or InputKey.Space or InputKey.Left or InputKey.Right or InputKey.Up or InputKey.Down when keyInput.Modifiers is InputModifiers.None && ScrollMarks?.Focus is { } focus:
                return ProcessPartKey(focus.Part, keyInput.Key);
            case InputKey.Enter when FocusedElement is { } element && Stops.IsStop(element):
                Activate(element);
                return true;
            case InputKey.Space when keyInput.Modifiers is InputModifiers.None && FocusedElement is { } title && FocusStops.IsDetailsTitle(title):
                Activate(title);
                return true;
            default:
                return false;
        }
    }

    // On a scroll button, the arrow keys still scroll.
    private bool ProcessPartKey(StyleTarget part, InputKey key)
    {
        if (key is InputKey.Enter or InputKey.Space)
        {
            ActivatePart(part, true);
            return true;
        }

        return ActivateNeighbor(part, key);
    }

    // The result is false if the message ends in this direction.
    private bool MoveFocus(bool isForward)
    {
        if (CreateNavigator()?.FindNext(FindCurrentStop(), _focusStart?.Start, isForward) is not { } stop)
        {
            LeaveElement();
            return false;
        }

        SelectStop(stop);
        return true;
    }

    private StyleTarget? FindCurrentStop()
    {
        if (ScrollMarks?.Focus is { } focus)
        {
            return focus.Part;
        }

        return CurrentElement is { } element
            ? new StyleTarget(element)
            : _lastPart;
    }

    private void SelectStop(StyleTarget stop)
    {
        ClearSelection();
        if (stop.PseudoElement is null)
        {
            ChangeFocus(stop.Element, true);
            ReportFocus();
            if (_fieldEditor is { HasSeveralLines: false } editor)
            {
                // The next letter usually replaces the text.
                editor.SelectAll();
                ReportSelection();
            }
        }
        else
        {
            FocusPart(stop, true);
        }

        if (FindStopBounds(stop) is not { } bounds)
        {
            return;
        }

        if (stop.PseudoElement is null)
        {
            ShowElement(stop.Element, bounds);
        }
        else
        {
            ShowPlace(ScrollMarks?.FindNode(stop), bounds);
        }

        Host.ScreenReader?.MoveFocus(stop, bounds);
    }

    private void ChangeFocus(Element element, bool isVisible)
    {
        _lastPart = null;
        ScrollMarks?.RemoveFocus();
        var options = new FocusOptions { IsFocusVisible = isVisible };
        if (!FocusRules.IsFocusable(element))
        {
            // The document does not contain the title that the browser displays, so the whole
            // element "details" stands for it. The other elements are boxes with scroll bars.
            element.Document.MoveFocus(element, options);
        }
        else
        {
            element.Focus(options);
        }

        FollowFocus();
    }

    // The next element is the first one again.
    private void LeaveElement()
    {
        _focusStart = null;
        _lastPart = null;
        var hadPart = ScrollMarks?.RemoveFocus() ?? false;
        var element = CurrentElement;
        if (hadPart || element is not null)
        {
            CloseList();
            element?.Blur();
            FollowFocus();
            FocusedLink = null;
            Host.ScreenReader?.EndFocus();
            UpdatePage();
        }
    }

    // The style of the current element has changed.
    private void ReportFocus()
    {
        if (CurrentElement is not null)
        {
            UpdateFocusedLink();
            UpdatePage();
        }
        else if (ScrollMarks?.Focus is not null)
        {
            UpdatePage();
        }
    }

    private void UpdateFocusedLink()
    {
        FocusedLink = FocusedElement is { } element && FocusStops.IsLink(element)
            ? GetUri(element)
            : null;
    }

    private FocusNavigator? CreateNavigator()
    {
        return LoadedDocument is { } loadedDocument && CreatePlaces() is { } places
            ? new FocusNavigator(loadedDocument.Styles, places, loadedDocument.ScrollMarks, Stops)
            : null;
    }

    private ViewRect? FindStopBounds(StyleTarget stop)
    {
        return CreateNavigator()?.FindPlace(stop) is { } place
            ? FindBounds(place)
            : null;
    }
}
