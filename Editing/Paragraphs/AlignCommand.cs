using System;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;

namespace HyperText.Editing.Paragraphs;

// Changes the place of the lines in the selected paragraphs.
internal sealed class AlignCommand : ContentCommand
{
    private const string PropertyName = "text-align";

    private readonly ParagraphAlignment _alignment;

    public AlignCommand(ParagraphAlignment alignment)
    {
        _alignment = alignment;
    }

    public static ParagraphAlignment Find(ContentTree tree, Element block)
    {
        var style = tree.GetStyle(block);
        var isRightToLeft = style.Direction.IsRightToLeft;
        switch (style.Text.TextAlign)
        {
            case CssValueKeyword.Center:
            case CssValueKeyword.WebkitCenter:
                return ParagraphAlignment.Center;
            case CssValueKeyword.Right:
            case CssValueKeyword.WebkitRight:
                return ParagraphAlignment.Right;
            case CssValueKeyword.Left:
            case CssValueKeyword.WebkitLeft:
                return ParagraphAlignment.Left;
            case CssValueKeyword.Justify:
                return ParagraphAlignment.Justify;
            case CssValueKeyword.End:
                return isRightToLeft
                    ? ParagraphAlignment.Left
                    : ParagraphAlignment.Right;
            case CssValueKeyword.Start:
                return isRightToLeft
                    ? ParagraphAlignment.Right
                    : ParagraphAlignment.Left;
            default:
                throw new InvalidOperationException($"The alignment '{style.Text.TextAlign}' is not known.");
        }
    }

    // Only changes the style of the block if it would have another alignment otherwise.
    public static void Set(ContentTree tree, Element block, ParagraphAlignment alignment)
    {
        block.RemoveAttribute(HtmlAttribute.Align);
        StyleText.Set(block, PropertyName, null);
        if (Find(tree, block) != alignment)
        {
            StyleText.Force(block, PropertyName, FindValue(alignment), () => Find(tree, block) == alignment);
        }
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
            if (Find(session.Tree, paragraph.Block) == _alignment)
            {
                return;
            }

            Set(session.Tree, blocks.Separate(paragraph), _alignment);
        });
    }

    private static string FindValue(ParagraphAlignment alignment)
    {
        return alignment switch
        {
            ParagraphAlignment.Left => "left",
            ParagraphAlignment.Center => "center",
            ParagraphAlignment.Right => "right",
            ParagraphAlignment.Justify => "justify",
            _ => throw new InvalidOperationException("The alignment is not defined."),
        };
    }
}
