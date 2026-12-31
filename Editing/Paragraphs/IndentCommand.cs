using System;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;

namespace HyperText.Editing.Paragraphs;

// Moves the selected paragraphs away from the edge or back. An item of a list changes its level.
internal sealed class IndentCommand : ContentCommand
{
    private readonly bool _isOutdent;

    public IndentCommand(bool isOutdent)
    {
        _isOutdent = isOutdent;
    }

    internal override int CountAddedLevels(EditSession session)
    {
        return _isOutdent
            ? 0
            : ListCommand.AddedLevelCount;
    }

    protected override bool CanChange(EditSession session)
    {
        if (!_isOutdent)
        {
            return true;
        }

        var editor = new ListEditor(session);
        return new BlockEditor(session).FindSelected().Exists(paragraph =>
            editor.FindItem(paragraph) is not null
            || Indentation.Find(session, paragraph.Block) > 0
            || FindIndentElement(session, paragraph) is not null);
    }

    protected override void Change(EditSession session)
    {
        var editor = new ListEditor(session);
        var blocks = new BlockEditor(session);
        var paragraphs = blocks.PrepareSelected();
        var keeper = new SelectionKeeper(session);
        foreach (var item in editor.FindOuterItems(paragraphs))
        {
            ChangeLevel(session, editor, item);
        }

        foreach (var paragraph in paragraphs)
        {
            // An item that has become a normal paragraph has already moved.
            if (editor.FindItem(paragraph) is null)
            {
                ChangeMargin(session, blocks, blocks.Refresh(paragraph));
            }
        }

        keeper.Restore();
    }

    private void ChangeLevel(EditSession session, ListEditor editor, ListItemElement item)
    {
        if (_isOutdent)
        {
            editor.Lift(item);
        }
        else if (!editor.Nest(item) && item.ParentElement is { Parent: not (ListItemElement or OrderedListElement or UnorderedListElement) } list)
        {
            // The first item does not have another one above, so the whole list moves. An inner
            // list only moves together with the item above it.
            Indentation.Set(session, list, Indentation.Find(session, list) + Indentation.Step);
        }
    }

    private void ChangeMargin(EditSession session, BlockEditor blocks, Paragraph paragraph)
    {
        if (!_isOutdent)
        {
            var block = blocks.Separate(paragraph);
            Indentation.Set(session, block, Indentation.Find(session, block) + Indentation.Step);
            return;
        }

        if (Indentation.Find(session, paragraph.Block) > 0 && !session.Tree.IsFrame(paragraph.Block))
        {
            var block = blocks.Separate(paragraph);
            Indentation.Set(session, block, Math.Max(0, Indentation.Find(session, paragraph.Block) - Indentation.Step));
        }
        else if (FindIndentElement(session, paragraph) is { } indent)
        {
            var block = blocks.Separate(paragraph);
            blocks.Isolate(block, block, indent.Parent!);
            StructureEditor.Unwrap(indent);
        }
    }

    // Some mail programs use the element for quotes to move text to the right.
    private static Element? FindIndentElement(EditSession session, Paragraph paragraph)
    {
        for (var element = paragraph.Block; element is not null && element != session.Root; element = element.ParentElement)
        {
            if (element is QuoteElement)
            {
                return DocumentParts.IsQuote(element)
                    ? null
                    : element;
            }

            if (session.Tree.IsFrame(element))
            {
                return null;
            }
        }

        return null;
    }
}
