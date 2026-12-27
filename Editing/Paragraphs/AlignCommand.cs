using System;
using Std.Html.Css;
using Std.Html.Dom;
using Std.Html.Editing.Commands;
using Std.Html.Editing.Content;
using Std.Html.Editing.Formats;

namespace Std.Html.Editing.Paragraphs;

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

    protected override void Change(EditSession session)
    {
        var blocks = new BlockEditor(session);
        blocks.ChangeSelected(paragraph =>
        {
            if (Find(session.Tree, paragraph.Block) == _alignment)
            {
                return;
            }

            var block = blocks.Separate(paragraph);
            block.RemoveAttribute(HtmlAttribute.Align);
            StyleText.Set(block, PropertyName, null);
            if (Find(session.Tree, block) != _alignment)
            {
                StyleText.Force(block, PropertyName, FindValue(), () => Find(session.Tree, block) == _alignment);
            }
        });
    }

    private string FindValue()
    {
        return _alignment switch
        {
            ParagraphAlignment.Left => "left",
            ParagraphAlignment.Center => "center",
            ParagraphAlignment.Right => "right",
            ParagraphAlignment.Justify => "justify",
            _ => throw new InvalidOperationException("The alignment is not defined."),
        };
    }
}
