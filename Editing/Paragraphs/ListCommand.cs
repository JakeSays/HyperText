using Std.Html.Dom;
using Std.Html.Editing.Commands;
using Std.Html.Editing.Content;

namespace Std.Html.Editing.Paragraphs;

// Turns the selected paragraphs into a list, or a list into normal paragraphs.
internal sealed class ListCommand : ContentCommand
{
    private readonly HtmlTag _listTag;

    public ListCommand(HtmlTag listTag)
    {
        _listTag = listTag;
    }

    public static void Toggle(EditSession session, HtmlTag listTag)
    {
        var editor = new ListEditor(session);
        var blocks = new BlockEditor(session);
        var paragraphs = blocks.PrepareSelected();
        var keeper = new SelectionKeeper(session);
        if (paragraphs.TrueForAll(paragraph => editor.FindItem(paragraph)?.ParentElement?.Tag == listTag))
        {
            foreach (var item in editor.FindOuterItems(paragraphs))
            {
                editor.Remove(item);
            }
        }
        else if (session.IsCollapsed && editor.FindItem(paragraphs[0]) is { } item)
        {
            // If nothing is selected, the user means the whole list.
            ListEditor.ChangeKind(item.ParentElement!, listTag);
        }
        else
        {
            foreach (var paragraph in paragraphs)
            {
                Change(editor, blocks.Refresh(paragraph), listTag);
            }
        }

        keeper.Restore();
    }

    protected override void Change(EditSession session)
    {
        Toggle(session, _listTag);
    }

    private static void Change(ListEditor editor, Paragraph paragraph, HtmlTag listTag)
    {
        if (editor.FindItem(paragraph) is not { } item)
        {
            editor.Create(paragraph, listTag);
        }
        else if (item.ParentElement!.Tag != listTag)
        {
            editor.ChangeKind(item, listTag);
        }
    }
}
