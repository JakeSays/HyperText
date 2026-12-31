using System;
using HyperText.Dom.Events;
using HyperText.Dom.Focus;
using HyperText.Dom.Popovers;

namespace HyperText.Dom.Elements;

public sealed partial class DialogElement
{
    private const string ShowModalCommand = "show-modal";
    private const string CloseCommand = "close";
    private const string RequestCloseCommand = "request-close";
    private const string AnyClosing = "any";
    private const string RequestClosing = "closerequest";
    private const string NoClosing = "none";

    private readonly ToggleReporter _reporter;

    // Gets the focus back after the dialog box closed.
    private Element? _previousFocus;

    /// <summary>
    /// What the dialog box returned when it closed, usually the value of the button that the user
    /// clicked.
    /// </summary>
    public string ReturnValue { get; set; } = "";

    /// <summary>
    /// What the user can do to close the dialog box: click anywhere else (<c>any</c>), only press a
    /// key such as Escape (<c>closerequest</c>), or neither (<c>none</c>). If the <c>closedby</c>
    /// attribute is missing, this depends on whether the dialog box is modal.
    /// </summary>
    public string ClosedBy
    {
        get
        {
            var keyword = GetKeyword(HtmlAttribute.Closedby);
            if (keyword is AnyClosing or RequestClosing or NoClosing)
            {
                return keyword;
            }

            return IsModal
                ? RequestClosing
                : NoClosing;
        }

        set => SetAttribute(HtmlAttribute.Closedby, value);
    }

    // Whether the user cannot work with the rest of the document while the dialog box is open.
    internal bool IsModal { get; private set; }

    internal DialogElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
        _reporter = new ToggleReporter(this);
    }

    /// <summary>
    /// Opens the dialog box. The user can still work with the rest of the document.
    /// </summary>
    /// <exception cref="DomException">The dialog box is open already, and it is modal.</exception>
    public void Show()
    {
        if (IsOpen)
        {
            if (IsModal)
            {
                throw new DomException(DomErrorKind.InvalidState, "The dialog box is open and modal.");
            }

            return;
        }

        if (SendToggleEvent(true, null) && !IsOpen)
        {
            Open(false, null);
        }
    }

    /// <summary>
    /// Opens the dialog box in front of the document. The user cannot work with anything else until
    /// it is closed.
    /// </summary>
    /// <exception cref="DomException">
    /// The dialog box is open already and not modal, or it is a popover that is open, or it is not
    /// in a document.
    /// </exception>
    public void ShowModal()
    {
        ShowModal(null);
    }

    /// <summary>Closes the dialog box. If it is closed already, nothing happens.</summary>
    /// <param name="returnValue">
    /// The new <see cref="ReturnValue" />, or null to keep the old one.
    /// </param>
    public void Close(string? returnValue = null)
    {
        Close(returnValue, null);
    }

    /// <summary>
    /// Closes the dialog box as if the user had pressed the Escape key. A listener of the event
    /// <c>cancel</c> can prevent this.
    /// </summary>
    /// <param name="returnValue">
    /// The new <see cref="ReturnValue" />, or null to keep the old one.
    /// </param>
    public void RequestClose(string? returnValue = null)
    {
        RequestClose(returnValue, null);
    }

    internal static bool IsCommand(string command)
    {
        return command is ShowModalCommand or CloseCommand or RequestCloseCommand;
    }

    // For the attribute "command" of a button.
    internal void RunCommand(string command, ButtonElement source)
    {
        var value = source.GetAttribute(HtmlAttribute.Value);
        switch (command)
        {
            case ShowModalCommand:
                if (!IsOpen && !IsPopoverOpen)
                {
                    ShowModal(source);
                }

                break;
            case CloseCommand:
                Close(value, source);
                break;
            case RequestCloseCommand:
                RequestClose(value, source);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(command), command, "The command is not defined.");
        }
    }

    // The element left the document. It is still open there, but not modal anymore.
    internal void ForgetModalState()
    {
        IsModal = false;
        Document.OpenElements.Remove(this);
    }

    private void ShowModal(Element? source)
    {
        if (IsOpen)
        {
            if (IsModal)
            {
                return;
            }

            throw new DomException(DomErrorKind.InvalidState, "The dialog box is open already.");
        }

        if (!IsConnected || IsPopoverOpen)
        {
            throw new DomException(DomErrorKind.InvalidState, "The dialog box is not in a document, or it is an open popover.");
        }

        // A listener can change everything.
        if (SendToggleEvent(true, source) && !IsOpen && IsConnected && !IsPopoverOpen)
        {
            Open(true, source);
        }
    }

    private void Open(bool isModal, Element? source)
    {
        _reporter.Queue(true, source);
        IsOpen = true;
        IsModal = isModal;
        var open = Document.OpenElements;
        if (isModal)
        {
            open.MoveToTop(this);
        }

        Document.CompleteStateChange(this);
        _previousFocus = Document.FocusTarget;
        var owner = PopoverRules.FindOwner(this, open.AutoPopovers, source);
        PopoverRules.HideUntil(Document, owner, false, true);
        FocusRules.EnterDialog(this);
    }

    private void RequestClose(string? returnValue, Element? source)
    {
        if (!IsOpen)
        {
            return;
        }

        var options = new EventOptions
        {
            IsCancelable = true,
        };
        if (DispatchTrustedEvent(new Event("cancel", options)))
        {
            Close(returnValue, source);
        }
    }

    private void Close(string? returnValue, Element? source)
    {
        if (!IsOpen)
        {
            return;
        }

        SendToggleEvent(false, source);
        if (!IsOpen)
        {
            return;
        }

        _reporter.Queue(false, source);
        IsOpen = false;
        var wasModal = IsModal;
        ForgetModalState();
        ReturnValue = returnValue ?? ReturnValue;
        Document.CompleteStateChange(this);
        if (_previousFocus is { } previousFocus)
        {
            _previousFocus = null;
            if (wasModal || (Document.FocusTarget is { } focus && ContainsWithShadows(focus)))
            {
                var options = new FocusOptions
                {
                    PreventsScrolling = true,
                };
                previousFocus.Focus(options);
            }
        }

        Document.Microtasks.Enqueue(() => DispatchTrustedEvent(new Event("close")));
    }

    // The result is false if a listener prevents the change, which is only possible for opening.
    private bool SendToggleEvent(bool isOpening, Element? source)
    {
        return DispatchTrustedEvent(ToggleReporter.CreateEvent("beforetoggle", !isOpening, isOpening, isOpening, source));
    }
}
