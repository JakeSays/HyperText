using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Dom.MathMl;
using HyperText.Dom.Svg;

namespace HyperText.Dom.Focus;

// Which elements can have the focus. Whether a style sheet hides an element does not count here.
internal static class FocusRules
{
    public static bool IsFocusable(Element element)
    {
        return element.IsConnected && HasFocusArea(element) && !IsInert(element);
    }

    // The place in the order of the Tab key: 0 for elements that a user works with, and -1 for all
    // others.
    public static int GetDefaultTabIndex(Element element)
    {
        var hasPlace = element is HyperlinkElement or SvgAnchorElement or MathMlAnchorElement or ButtonElement or FrameElement or InlineFrameElement
            or InputElement or ObjectElement or SelectElement or TextAreaElement
            or HtmlElement { IsDetailsSummary: true };
        return hasPlace
            ? 0
            : -1;
    }

    // The element that gets the focus in place of one with a shadow tree. Null if there is none.
    public static Element? FindTarget(Element element)
    {
        if (element.ShadowRoot is { Options.DelegatesFocus: true })
        {
            return element.Document.FocusTarget is { } current && element.ContainsWithShadows(current)
                ? current
                : FindInside(element, false);
        }

        return IsFocusable(element)
            ? element
            : null;
    }

    // Moves the focus into a dialog box that just opened. If nothing inside can have it, the dialog
    // box itself gets it.
    public static void EnterDialog(DialogElement dialog)
    {
        var target = dialog.HasAutofocus
            ? dialog
            : FindInside(dialog, false);
        dialog.Document.MoveFocus(target ?? dialog, null);
    }

    // Other popovers only get the focus if the markup requests that.
    public static void EnterPopover(HtmlElement element)
    {
        if (element is DialogElement dialog)
        {
            EnterDialog(dialog);
            return;
        }

        var target = element.HasAutofocus
            ? FindTarget(element)
            : FindInside(element, true);
        if (target is not null)
        {
            element.Document.MoveFocus(target, null);
        }
    }

    // The element with the "autofocus" attribute comes first, and then the first one that can have
    // the focus.
    private static Element? FindInside(Element element, bool needsAutofocus)
    {
        ContainerNode root = element;
        if (element.ShadowRoot is { } shadowRoot)
        {
            if (!shadowRoot.Options.DelegatesFocus)
            {
                return null;
            }

            root = shadowRoot;
        }

        Element? first = null;
        foreach (var node in root.Descendants)
        {
            if (node is not Element candidate)
            {
                continue;
            }

            var isChosen = candidate.HasAttribute(HtmlAttribute.Autofocus);

            // A dialog box skips what the Tab key skips.
            var isPossible = first is null && !needsAutofocus && (element is not DialogElement || candidate.TabIndex >= 0 || candidate.ShadowRoot is not null);
            if ((isChosen || isPossible) && FindTarget(candidate) is { } target)
            {
                if (isChosen)
                {
                    return target;
                }

                first = target;
            }
        }

        return first;
    }

    private static bool HasFocusArea(Element element)
    {
        if (NumberRules.ParseInteger(element.GetAttribute(HtmlAttribute.Tabindex)) is not null)
        {
            return element is not HtmlElement { IsActuallyDisabled: true };
        }

        return element switch
        {
            HyperlinkElement or SvgAnchorElement or MathMlAnchorElement => element.HasActivationBehavior,
            InputElement { FieldKind: FieldKind.Hidden } => false,
            InputElement or ButtonElement or SelectElement or TextAreaElement => !((HtmlElement)element).IsActuallyDisabled,
            InlineFrameElement or FrameElement or EmbedElement or ObjectElement => true,
            MediaElement media => media.HasControls,

            // The outermost element of an editable part.
            HtmlElement html => html.IsDetailsSummary || html.ContentEditable is EditingMode.Editable or EditingMode.PlainText,
            _ => false,
        };
    }

    // Whether the user cannot work with the element, because of an attribute or because a dialog
    // box is in front of it.
    private static bool IsInert(Element element)
    {
        var modalDialog = element.Document.OpenElements.ModalDialog;
        for (Node? node = element; node is not null; node = node.ParentOrHost)
        {
            if (node is HtmlElement { IsInert: true })
            {
                return true;
            }

            if (node == modalDialog)
            {
                return false;
            }
        }

        return modalDialog is not null;
    }
}
