using Avalonia;
using Avalonia.Input;
using Avalonia.VisualTree;
using HyperText.Controls.Accessibility;
using HyperText.Controls.Html;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Focus;
using HyperText.Layout.Boxes;
using HyperText.Style;

namespace HyperText.Controls.Viewer;

// Going through the links, scroll buttons and similar elements with the Tab key
public sealed partial class HtmlViewer
{
    /// <summary>Defines the property <see cref="FocusedLink" />.</summary>
    public static readonly DirectProperty<HtmlViewer, string?> FocusedLinkProperty =
        AvaloniaProperty.RegisterDirect<HtmlViewer, string?>(nameof(FocusedLink), viewer => viewer.FocusedLink);

    private string? _focusedLink;

    // Where the user clicked. The Tab key goes on to the next element after this place, also if the
    // document changes in the meantime.
    private DomRange? _focusStart;

    // The scroll button or mark that had the focus last. A button loses it if it does not have an
    // effect anymore, and the Tab key still continues there.
    private StyleTarget? _lastPart;

    /// <summary>
    /// The URI of the link that the user has selected with the Tab key, or null. The message
    /// displays a ring around this link, and the Enter key activates it. An application should
    /// display the URI in the same place as <see cref="HtmlControl.HoveredLink" />.
    /// </summary>
    public string? FocusedLink
    {
        get => _focusedLink;
        private set => SetAndRaise(FocusedLinkProperty, ref _focusedLink, value);
    }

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

    /// <summary>Displays the ring around the current element.</summary>
    /// <param name="e">Information about the change.</param>
    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);

        // For screen readers, an inner control has the focus in place of an element. The message is
        // active in both cases.
        if (Document is not { } document || e.Source is PeerOwner)
        {
            return;
        }

        document.HasFocus = true;
        if (e.NavigationMethod is not NavigationMethod.Tab)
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
        if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            MoveFocus(false);
        }
    }

    /// <summary>Hides the ring around the current element.</summary>
    /// <param name="e">Information about the change.</param>
    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        var staysInside = e.NewFocusedElement is Visual element && (element == this || this.IsVisualAncestorOf(element));
        if (!staysInside && Document is { } document)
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
        Peer?.EndFocus();
        ConnectDocument();
        if (Document is { } document)
        {
            document.HasFocus = IsFocused;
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
        if (!IsKeyboardFocusWithin)
        {
            Focus();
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

    private bool ProcessFocusKey(KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Tab when e.KeyModifiers is KeyModifiers.None:
                return MoveFocus(true);
            case Key.Tab when e.KeyModifiers is KeyModifiers.Shift:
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
            case Key.Enter or Key.Space or Key.Left or Key.Right or Key.Up or Key.Down when e.KeyModifiers is KeyModifiers.None && ScrollMarks?.Focus is { } focus:
                return ProcessPartKey(focus.Part, e.Key);
            case Key.Enter when FocusedElement is { } element && Stops.IsStop(element):
                Activate(element);
                return true;
            case Key.Space when e.KeyModifiers is KeyModifiers.None && FocusedElement is { } title && FocusStops.IsDetailsTitle(title):
                Activate(title);
                return true;
            default:
                return false;
        }
    }

    // On a scroll button, the arrow keys still scroll.
    private bool ProcessPartKey(StyleTarget part, Key key)
    {
        if (key is Key.Enter or Key.Space)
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

        Peer?.MoveFocus(stop, bounds);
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
            Peer?.EndFocus();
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

    private Rect? FindStopBounds(StyleTarget stop)
    {
        return CreateNavigator()?.FindPlace(stop) is { } place
            ? FindBounds(place)
            : null;
    }
}
