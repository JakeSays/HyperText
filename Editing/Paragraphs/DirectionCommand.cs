using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;

namespace HyperText.Editing.Paragraphs;

// Changes the side where the lines of the selected paragraphs start. An indented paragraph is
// indented on the other side after this.
internal sealed class DirectionCommand : ContentCommand
{
    private const string PropertyName = "direction";

    private readonly WritingDirection _direction;

    public DirectionCommand(WritingDirection direction)
    {
        _direction = direction;
    }

    public static WritingDirection Find(ContentTree tree, Element block)
    {
        return tree.GetStyle(block).Direction.IsRightToLeft
            ? WritingDirection.RightToLeft
            : WritingDirection.LeftToRight;
    }

    internal override int CountAddedLevels(EditSession session)
    {
        return 1;
    }

    protected override void Change(EditSession session)
    {
        var blocks = new BlockEditor(session);
        blocks.ChangeSelected(paragraph =>
        {
            // The space for the bullets belongs to the list, so an item cannot change alone.
            var list = FindOuterList(session, paragraph);
            if (list is not null)
            {
                SetDirection(session, list);
                ResetInnerElements(session, paragraph, list);
            }
            else if (Find(session.Tree, paragraph.Block) != _direction)
            {
                SetDirection(session, blocks.Separate(paragraph));
            }
        });
    }

    // The outermost list with the paragraph, or null. A list around the table with the paragraph
    // does not count.
    private static Element? FindOuterList(EditSession session, Paragraph paragraph)
    {
        Element? list = null;
        for (var element = paragraph.Block; element is not null && element != session.Root; element = element.ParentElement)
        {
            if (ListEditor.IsList(element))
            {
                list = element;
            }

            if (session.Tree.IsFrame(element))
            {
                break;
            }
        }

        return list;
    }

    private void SetDirection(EditSession session, Element block)
    {
        const string LeftToRight = "ltr";
        const string RightToLeft = "rtl";
        if (Find(session.Tree, block) == _direction)
        {
            return;
        }

        var margin = Indentation.Find(session, block);
        if (margin > 0)
        {
            Indentation.Set(session, block, 0);
        }

        block.RemoveAttribute(HtmlAttribute.Dir);
        StyleText.Set(block, PropertyName, null);
        var value = _direction switch
        {
            WritingDirection.LeftToRight => LeftToRight,
            WritingDirection.RightToLeft => RightToLeft,
            _ => throw new InvalidOperationException("The direction is not defined."),
        };
        if (Find(session.Tree, block) != _direction)
        {
            block.SetAttribute(HtmlAttribute.Dir, value);
        }

        if (Find(session.Tree, block) != _direction)
        {
            StyleText.Force(block, PropertyName, value, () => Find(session.Tree, block) == _direction);
        }

        if (margin > 0)
        {
            Indentation.Set(session, block, margin);
        }
    }

    // An item or an inner list can have a direction of its own. The outer elements come first,
    // because the inner ones inherit from them.
    private void ResetInnerElements(EditSession session, Paragraph paragraph, Element list)
    {
        var elements = new Stack<Element>();
        for (var element = paragraph.Block; element != list; element = element.ParentElement!)
        {
            elements.Push(element);
        }

        foreach (var element in elements)
        {
            SetDirection(session, element);
        }
    }
}
