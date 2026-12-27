using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Std.Html.Controls.Messages;
using Std.Html.Dom;
using Std.Html.Dom.Focus;

namespace Std.Html.Controls.Viewer;

// Going through the links with the Tab key
public sealed partial class HtmlViewer
{
    /// <summary>Defines the property <see cref="FocusedLink" />.</summary>
    public static readonly DirectProperty<HtmlViewer, string?> FocusedLinkProperty =
        AvaloniaProperty.RegisterDirect<HtmlViewer, string?>(nameof(FocusedLink), viewer => viewer.FocusedLink);

    private string? _focusedLink;

    // Where the user clicked. The Tab key goes on to the next link after this place.
    private DomPosition? _linkStart;

    /// <summary>
    /// The address of the link that the user has selected with the Tab key, or null. The message displays a ring around this link, and the
    /// Enter key activates it. An application should display the address in the same place as <see cref="MessageControl.HoveredLink" />.
    /// </summary>
    public string? FocusedLink
    {
        get => _focusedLink;
        private set => SetAndRaise(FocusedLinkProperty, ref _focusedLink, value);
    }

    // The link that has the focus in the document, even if a click is the reason
    private Element? CurrentLink => Document?.FocusTarget;

    /// <summary>Displays the ring around the current link.</summary>
    /// <param name="e">Information about the change.</param>
    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        if (Document is not { } document)
        {
            return;
        }

        document.HasFocus = true;
        if (e.NavigationMethod is not NavigationMethod.Tab)
        {
            ReportLink();
            return;
        }

        // The first stop is the control itself, so that the keys for scrolling work. In the other direction, it is the last one.
        LeaveLink();
        if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            MoveToLink(false);
        }
    }

    /// <summary>Hides the ring around the current link.</summary>
    /// <param name="e">Information about the change.</param>
    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        if (Document is { } document)
        {
            document.HasFocus = false;
            ReportLink();
        }
    }

    private protected override void OnMessageChanged()
    {
        _linkStart = null;
        if (Document is { } document)
        {
            document.HasFocus = IsFocused;
        }

        FocusedLink = null;
    }

    // A click on a link also makes it the current one, but does not display the ring.
    private protected override void OnLinkPressed(Element? link, DomPosition? position)
    {
        LeaveLink();
        _linkStart = position;
        if (link is not null)
        {
            link.Focus(new FocusOptions { IsFocusVisible = false });
            ReportLink();
        }
    }

    // The Tab key continues at the place where the user is now.
    private protected override void OnMoved(DomPosition position)
    {
        LeaveLink();
        _linkStart = position;
    }

    private protected override Element? FindMenuElement()
    {
        return _focusedLink is null
            ? base.FindMenuElement()
            : CurrentLink;
    }

    private protected override Point FindMenuPoint()
    {
        return _focusedLink is not null && FindLinkBounds(CurrentLink!) is { } bounds
            ? bounds.BottomLeft
            : base.FindMenuPoint();
    }

    private bool ProcessLinkKey(KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Tab when e.KeyModifiers is KeyModifiers.None:
                return MoveToLink(true);
            case Key.Tab when e.KeyModifiers is KeyModifiers.Shift:
                if (CurrentLink is null && _linkStart is null)
                {
                    // The control itself is the current stop, so the key goes back to the control before it.
                    return false;
                }

                MoveToLink(false);
                return true;
            case Key.Enter when _focusedLink is not null:
                Activate(CurrentLink!);
                return true;
            default:
                return false;
        }
    }

    // The result is false if there are no more links in this direction.
    private bool MoveToLink(bool isForward)
    {
        if (CreateNavigator()?.FindNext(CurrentLink, _linkStart, isForward) is not { } link)
        {
            LeaveLink();
            return false;
        }

        ClearSelection();
        link.Focus(new FocusOptions { IsFocusVisible = true });
        ReportLink();
        if (FindLinkBounds(link) is { } bounds)
        {
            // The ring is outside of the link.
            const double Margin = 8;
            this.BringIntoView(bounds.Inflate(Margin).Intersect(new Rect(Bounds.Size)));
        }

        return true;
    }

    // The next link is the first one again.
    private void LeaveLink()
    {
        _linkStart = null;
        if (CurrentLink is { } link)
        {
            link.Blur();
            FocusedLink = null;
            UpdatePage();
        }
    }

    // The style of the current link has changed.
    private void ReportLink()
    {
        if (Document is { FocusTarget: { } link } document)
        {
            FocusedLink = document is { HasFocus: true, IsFocusVisible: true }
                ? GetAddress(link)
                : null;
            UpdatePage();
        }
    }

    private LinkNavigator? CreateNavigator()
    {
        return CurrentMessage is { } message && CreatePlaces() is { } places
            ? new LinkNavigator(message.Styles, places)
            : null;
    }

    private Rect? FindLinkBounds(Element link)
    {
        return CreateNavigator()?.FindPlace(link) is { } place
            ? FindBounds(place)
            : null;
    }
}
