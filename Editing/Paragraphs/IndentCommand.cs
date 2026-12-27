using System;
using System.Globalization;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Editing.Commands;
using Std.Html.Editing.Content;
using Std.Html.Editing.Formats;

namespace Std.Html.Editing.Paragraphs;

// Moves the selected paragraphs away from the edge or back. An item of a list changes its level.
internal sealed class IndentCommand : ContentCommand
{
    // The distance that browsers use for lists and quotes
    private const int Step = 40;

    private readonly bool _isOutdent;

    public IndentCommand(bool isOutdent)
    {
        _isOutdent = isOutdent;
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
            || FindMargin(session, paragraph.Block) > 0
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
        else if (!editor.Nest(item) && item.ParentElement is { Parent: not ListItemElement } list)
        {
            // The first item does not have another one above, so the whole list moves.
            SetMargin(session, list, FindMargin(session, list) + Step);
        }
    }

    private void ChangeMargin(EditSession session, BlockEditor blocks, Paragraph paragraph)
    {
        if (!_isOutdent)
        {
            var block = blocks.Separate(paragraph);
            SetMargin(session, block, FindMargin(session, block) + Step);
            return;
        }

        if (FindMargin(session, paragraph.Block) > 0 && !session.Tree.IsFrame(paragraph.Block))
        {
            var block = blocks.Separate(paragraph);
            SetMargin(session, block, Math.Max(0, FindMargin(session, paragraph.Block) - Step));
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
                return MessageParts.IsQuote(element)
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

    private static float FindMargin(EditSession session, Element block)
    {
        if (block == session.Root)
        {
            return 0;
        }

        var style = session.Tree.GetStyle(block);
        var margin = style.Direction.IsRightToLeft
            ? style.Edge.MarginRight
            : style.Edge.MarginLeft;
        return margin.IsKeyword || margin.HasPercentage
            ? 0
            : margin.Number / style.EffectiveZoom;
    }

    private static void SetMargin(EditSession session, Element block, float margin)
    {
        var property = session.Tree.GetStyle(block).Direction.IsRightToLeft
            ? "margin-right"
            : "margin-left";
        StyleText.Set(block, property, null);
        if (Math.Abs(FindMargin(session, block) - margin) > 0)
        {
            StyleText.Set(block, property, margin.ToString(CultureInfo.InvariantCulture) + "px");
        }
    }
}
