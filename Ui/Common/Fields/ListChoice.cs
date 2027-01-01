using System.Collections.Immutable;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Style;

namespace HyperText.Ui.Common.Fields;

// A line in the popup of a list
internal sealed class ListChoice
{
    // The option, or null for the title of a group or a line between options
    public OptionElement? Option { get; }

    public string Text { get; }

    // What appears beside the text, or an empty string
    public string Detail { get; }

    public bool IsEnabled => Option is { IsActuallyDisabled: false };

    // Whether the option belongs to a group.
    public bool IsInGroup => Option?.FindGroup() is not null;

    public bool IsLine => Option is null && Text.Length == 0;

    private ListChoice(OptionElement? option, string text, string detail = "")
    {
        Option = option;
        Text = text;
        Detail = detail;
    }

    // Everything in a list that its style does not hide
    public static ImmutableArray<ListChoice> FindAll(SelectElement select, StyleEngine styles)
    {
        var choices = ImmutableArray.CreateBuilder<ListChoice>();
        var node = select.FirstChild;
        while (node is not null)
        {
            var isHidden = node is Element element && styles.GetStyle(element).Style.Box.Display.IsNone;
            var isBoundary = isHidden || SelectElement.IsOptionBoundary(node, select);
            if (!isHidden)
            {
                Add(node, select, choices);
            }

            node = isBoundary
                ? node.GetNextSkippingChildren(select)
                : node.GetNext(select);
        }

        return choices.DrainToImmutable();
    }

    // A suggestion for a text field. The value replaces the text, and the label only describes it.
    public static ListChoice CreateSuggestion(OptionElement option)
    {
        var label = option.Label == option.Value
            ? ""
            : option.Label;
        return new ListChoice(option, option.Value, label);
    }

    // The text that the user sees
    public static string FindText(OptionElement option)
    {
        return option.GetAttribute(HtmlAttribute.Label) is { Length: > 0 } label
            ? label
            : option.Text;
    }

    private static void Add(Node node, SelectElement select, ImmutableArray<ListChoice>.Builder choices)
    {
        switch (node)
        {
            case OptionElement option when option.FindSelect() == select:
                choices.Add(new ListChoice(option, FindText(option)));
                break;
            case OptionGroupElement group when !SelectElement.IsOptionBoundary(group, select):
                var title = AsciiWhiteSpace.Collapse(group.Label);
                if (title.Length > 0)
                {
                    choices.Add(new ListChoice(null, title));
                }

                break;
            case HorizontalRuleElement:
                choices.Add(new ListChoice(null, ""));
                break;
        }
    }
}
