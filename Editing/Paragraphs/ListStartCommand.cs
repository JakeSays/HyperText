using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;

namespace HyperText.Editing.Paragraphs;

// Changes the first number of the list with the caret.
internal sealed class ListStartCommand : ContentCommand
{
    private readonly int _number;

    public ListStartCommand(int number)
    {
        _number = number;
    }

    // The list with the start of the selection, or null if it is not one with numbers
    public static OrderedListElement? FindList(EditSession session)
    {
        return session.Paragraphs.FindVisible(session.Start) is { } paragraph
            ? new ListEditor(session).FindItem(paragraph)?.Parent as OrderedListElement
            : null;
    }

    // The number of the first item. It can have one of its own.
    public static int FindNumber(OrderedListElement list)
    {
        return FindFirstItem(list) is { } item && item.HasAttribute(HtmlAttribute.Value)
            ? item.Value
            : list.Start;
    }

    protected override bool CanChange(EditSession session)
    {
        return FindList(session) is not null;
    }

    protected override void Change(EditSession session)
    {
        var list = FindList(session)!;
        FindFirstItem(list)?.RemoveAttribute(HtmlAttribute.Value);
        ListEditor.SetStart(list, _number);
    }

    private static ListItemElement? FindFirstItem(OrderedListElement list)
    {
        foreach (var child in list.Children)
        {
            if (child is ListItemElement item)
            {
                return item;
            }
        }

        return null;
    }
}
