using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Focus;
using HyperText.Dom.Svg;
using HyperText.Ui.Common.Fields;

namespace HyperText.Ui.Common.Viewer;

// The elements that a user can go to with the Tab key
internal sealed class FocusStops
{
    // Whether the user can work with form fields.
    private readonly bool _inputEnabled;

    public FocusStops(bool inputEnabled)
    {
        _inputEnabled = inputEnabled;
    }

    public static bool IsLink(Element element)
    {
        return element is HyperlinkElement or SvgAnchorElement;
    }

    // Whether the element opens and closes other content.
    public static bool IsDetailsTitle(Element element)
    {
        return element is HtmlElement { IsDetailsSummary: true } or DetailsElement { HasSummary: false };
    }

    public bool IsStop(Element element)
    {
        // If the title of "details" is missing, browsers display one that is not a part of the
        // document.
        return IsPossibleStop(element)
            && FindNumber(element) >= 0
            && (element is DetailsElement || FocusRules.IsFocusable(element));
    }

    // A number of zero stands for the usual order. A negative one keeps the key away.
    public int FindNumber(Element element)
    {
        return IsPossibleStop(element) && element is not DetailsElement
            ? element.TabIndex
            : 0;
    }

    private bool IsPossibleStop(Element element)
    {
        return IsLink(element) || IsDetailsTitle(element) || (_inputEnabled && FieldUse.IsField(element));
    }
}
