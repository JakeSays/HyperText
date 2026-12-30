using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;

namespace HyperText.Editing.Paragraphs;

// Turns the selected paragraphs into a list, or a list into normal paragraphs.
internal sealed class ListCommand : ContentCommand
{
    // A list, its item, and an element with the style of the paragraph
    public const int AddedLevelCount = 3;

    private readonly HtmlTag _listTag;

    public ListCommand(HtmlTag listTag)
    {
        _listTag = listTag;
    }

    // The command can also remove a list, which is always possible.
    internal override int CountAddedLevels(EditSession session)
    {
        var editor = new ListEditor(session);
        return new BlockEditor(session).FindSelected().TrueForAll(paragraph => editor.FindItem(paragraph) is not null)
            ? 0
            : AddedLevelCount;
    }

    public static void Toggle(EditSession session, HtmlTag listTag)
    {
        var editor = new ListEditor(session);
        var blocks = new BlockEditor(session);
        var paragraphs = blocks.PrepareSelected();
        var keeper = new SelectionKeeper(session);
        if (paragraphs.TrueForAll(paragraph => editor.FindItem(paragraph)?.ParentElement?.Tag == listTag))
        {
            foreach (var paragraph in paragraphs)
            {
                // Several paragraphs can be in the same item.
                if (editor.FindItem(blocks.Refresh(paragraph)) is { } listItem)
                {
                    editor.Remove(listItem);
                }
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
