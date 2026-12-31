using System.Collections.Generic;
using HyperText.Dom.Elements;
using HyperText.Dom.Events;
using HyperText.Dom.Focus;

namespace HyperText.Dom.Popovers;

// Opens and closes popovers, as the HTML Standard defines it. A popover with the mode "auto" closes
// the others, except for those that it belongs to.
internal static class PopoverRules
{
    private const string AutoMode = "auto";
    private const string HintMode = "hint";
    private const string ToggleCommand = "toggle-popover";
    private const string ShowCommand = "show-popover";
    private const string HideCommand = "hide-popover";
    private const string ShowAction = "show";
    private const string HideAction = "hide";

    public static bool IsCommand(string command)
    {
        return command is ToggleCommand or ShowCommand or HideCommand;
    }

    public static void RunCommand(HtmlElement popover, string command, Element source)
    {
        var isOpen = popover.IsPopoverOpen;
        if (isOpen && command is ToggleCommand or HideCommand)
        {
            Hide(popover, true, true, null);
        }
        else if (!isOpen && command is ToggleCommand or ShowCommand)
        {
            Show(popover, source);
        }
    }

    // For the attribute "popovertarget" of a button.
    public static void ActivateButton(HtmlElement button, Element? target, string action, Event activatingEvent)
    {
        if (target is not HtmlElement { Popover: not null } popover)
        {
            return;
        }

        // The click was inside of the popover itself, which is inside of the button.
        if (activatingEvent.OriginalTarget is Node clicked && popover.ContainsWithShadows(clicked) && button.ContainsWithShadows(popover))
        {
            return;
        }

        var isOpen = popover.IsPopoverOpen;
        if (isOpen && action is not ShowAction)
        {
            Hide(popover, true, true, null);
        }
        else if (!isOpen && action is not HideAction)
        {
            Show(popover, button);
        }
    }

    // The error is null if the element can open or close now.
    public static string? FindError(HtmlElement element, bool isOpenExpected, out DomErrorKind kind)
    {
        kind = DomErrorKind.InvalidState;
        if (element.Popover is null)
        {
            kind = DomErrorKind.NotSupported;
            return "The element does not have the 'popover' attribute.";
        }

        if (element.IsPopoverOpen != isOpenExpected)
        {
            return isOpenExpected
                ? "The popover is closed already."
                : "The popover is open already.";
        }

        if (!element.IsConnected)
        {
            return "The popover is not in a document.";
        }

        return element is DialogElement { IsModal: true }
            ? "The dialog box is open and modal."
            : null;
    }

    public static void Show(HtmlElement element, Element? source)
    {
        if (!CanShow(element))
        {
            return;
        }

        var state = element.CreatePopoverState();
        var wasChanging = state.IsChanging;
        state.IsChanging = true;
        try
        {
            ShowChecked(element, state, source, !wasChanging);
        }
        finally
        {
            state.IsChanging = wasChanging;
        }
    }

    // This also works if the element has just lost its attribute or its place in the document.
    public static void Hide(HtmlElement element, bool restoresFocus, bool sendsEvents, Element? source)
    {
        if (element.PopoverState is not { IsOpen: true } state)
        {
            return;
        }

        var wasChanging = state.IsChanging;
        state.IsChanging = true;
        try
        {
            HideChecked(element, state, restoresFocus, sendsEvents && !wasChanging, source);
        }
        finally
        {
            state.IsChanging = wasChanging;
        }
    }

    // Closes everything that does not belong to a certain popover. Null closes all of them.
    public static void HideUntil(Document document, HtmlElement? endpoint, bool restoresFocus, bool sendsEvents)
    {
        var open = document.OpenElements;
        if (endpoint is null)
        {
            HideAll(open.HintPopovers, restoresFocus, sendsEvents);
            HideAll(open.AutoPopovers, restoresFocus, sendsEvents);
            return;
        }

        if (open.HintPopovers.Contains(endpoint))
        {
            HideAfter(open.HintPopovers, endpoint, restoresFocus, sendsEvents);
            return;
        }

        HideAll(open.HintPopovers, restoresFocus, sendsEvents);
        if (open.AutoPopovers.Contains(endpoint))
        {
            HideAfter(open.AutoPopovers, endpoint, restoresFocus, sendsEvents);
        }
    }

    // Finds the open popover that a new one belongs to: one around it, or one around the button
    // that opens it.
    public static HtmlElement? FindOwner(HtmlElement element, List<HtmlElement> popovers, Element? source)
    {
        var closest = -1;
        Element?[] starts = [element.GetComposedParent() as Element, source];
        foreach (var start in starts)
        {
            var candidate = FindOpenAround(start);

            // A popover that closes others cannot belong to a hint.
            while (candidate is not null && element.Popover is AutoMode && candidate.PopoverState?.Mode is HintMode)
            {
                candidate = FindOpenAround(candidate.GetComposedParent() as Element);
            }

            if (candidate is not null)
            {
                closest = int.Max(closest, popovers.IndexOf(candidate));
            }
        }

        return closest < 0
            ? null
            : popovers[closest];
    }

    private static bool CanShow(HtmlElement element)
    {
        return FindError(element, false, out _) is null;
    }

    private static void ShowChecked(HtmlElement element, PopoverState state, Element? source, bool sendsEvents)
    {
        var isAllowed = element.DispatchTrustedEvent(ToggleReporter.CreateEvent("beforetoggle", false, true, true, source));
        if (!isAllowed || !CanShow(element))
        {
            return;
        }

        var document = element.Document;
        var open = document.OpenElements;
        var mode = element.Popover;
        var restoresFocus = false;
        if (mode is AutoMode or HintMode)
        {
            var popovers = PrepareList(element, mode, source, sendsEvents);

            // The events of the other popovers can have changed everything.
            if (element.Popover != mode || !CanShow(element))
            {
                return;
            }

            restoresFocus = open.AutoPopovers.Count == 0 && open.HintPopovers.Count == 0;
            popovers.Add(element);
        }

        state.Mode = mode;
        state.IsOpen = true;
        state.Invoker = source;
        state.PreviousFocus = null;
        open.MoveToTop(element);
        document.CompleteStateChange(element);

        var previousFocus = document.FocusTarget;
        FocusRules.EnterPopover(element);
        if (restoresFocus && element.Popover is not null)
        {
            state.PreviousFocus = previousFocus;
        }

        state.Reporter.Queue(true, source);
    }

    // Closes the popovers that the new one does not belong to, and chooses the list for it.
    private static List<HtmlElement> PrepareList(HtmlElement element, string mode, Element? source, bool sendsEvents)
    {
        var document = element.Document;
        var open = document.OpenElements;
        var owner = FindOwner(element, open.AutoPopovers, source);
        if (mode is AutoMode)
        {
            HideAll(open.HintPopovers, false, sendsEvents);
            HideUntil(document, owner, false, sendsEvents);
            return open.AutoPopovers;
        }

        if (FindOwner(element, open.HintPopovers, source) is { } hintOwner)
        {
            HideUntil(document, hintOwner, false, sendsEvents);
            return open.HintPopovers;
        }

        HideAll(open.HintPopovers, false, sendsEvents);
        if (owner is null)
        {
            return open.HintPopovers;
        }

        HideUntil(document, owner, false, sendsEvents);
        return open.AutoPopovers;
    }

    private static void HideChecked(HtmlElement element, PopoverState state, bool restoresFocus, bool sendsEvents, Element? source)
    {
        var document = element.Document;
        if (state.Mode is AutoMode or HintMode)
        {
            HideUntil(document, element, restoresFocus, sendsEvents);
        }

        if (sendsEvents && state.IsOpen)
        {
            element.DispatchTrustedEvent(ToggleReporter.CreateEvent("beforetoggle", true, false, false, source));

            // A listener can have opened another popover that belongs to this one.
            if (state.Mode is AutoMode or HintMode)
            {
                HideUntil(document, element, restoresFocus, false);
            }
        }

        // The events of the other popovers can have closed this one already.
        if (!state.IsOpen)
        {
            return;
        }

        var previousFocus = state.PreviousFocus;
        document.OpenElements.Remove(element);
        state.IsOpen = false;
        state.Mode = null;
        state.Invoker = null;
        state.PreviousFocus = null;
        document.CompleteStateChange(element);
        if (sendsEvents)
        {
            state.Reporter.Queue(false, source);
        }

        if (restoresFocus && previousFocus is not null && document.FocusTarget is { } focus && element.ContainsWithShadows(focus))
        {
            previousFocus.Focus();
        }
    }

    private static void HideAll(List<HtmlElement> popovers, bool restoresFocus, bool sendsEvents)
    {
        // A popover that opens again during its event would keep this loop going, so the later
        // rounds are silent.
        while (popovers.Count > 0)
        {
            for (var count = popovers.Count; count > 0 && popovers.Count > 0; count--)
            {
                Hide(popovers[^1], restoresFocus, sendsEvents, null);
            }

            sendsEvents = false;
        }
    }

    private static void HideAfter(List<HtmlElement> popovers, HtmlElement endpoint, bool restoresFocus, bool sendsEvents)
    {
        while (popovers.Contains(endpoint) && popovers[^1] != endpoint)
        {
            for (var count = popovers.Count; count > 0 && popovers.Contains(endpoint) && popovers[^1] != endpoint; count--)
            {
                Hide(popovers[^1], restoresFocus, sendsEvents, null);
            }

            sendsEvents = false;
        }
    }

    private static HtmlElement? FindOpenAround(Element? element)
    {
        for (var node = element; node is not null; node = node.GetComposedParent() as Element)
        {
            if (node is HtmlElement { PopoverState: { IsOpen: true, Mode: AutoMode or HintMode } } popover)
            {
                return popover;
            }
        }

        return null;
    }
}
