using System;
using System.Globalization;
using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;
using HyperText.Style.Values;

namespace HyperText.Editing.Paragraphs;

// Changes the distance of the lines in the selected paragraphs.
internal sealed class LineHeightCommand : ContentCommand
{
    private const string PropertyName = "line-height";
    private const int Precision = 3;

    // The multiple of the font size, or null if the font decides
    private readonly double? _factor;

    public LineHeightCommand(double? factor)
    {
        _factor = factor is { } value
            ? Math.Round(value, Precision)
            : null;
    }

    // The distance as a multiple of the font size, or null if the font decides.
    public static double? Find(ContentTree tree, Element block)
    {
        var style = tree.GetStyle(block);
        var height = style.Text.LineHeight;
        if (height.IsKeyword)
        {
            return null;
        }

        var factor = height.Kind is StyleLengthKind.Number || style.Font.FontSize <= 0
            ? height.Number
            : height.Number / style.Font.FontSize;
        return Math.Round(factor, Precision);
    }

    internal override int CountAddedLevels(EditSession session)
    {
        return 1;
    }

    protected override void Change(EditSession session)
    {
        var tree = session.Tree;
        var blocks = new BlockEditor(session);
        blocks.ChangeSelected(paragraph =>
        {
            RemoveInnerHeights(session, paragraph);
            if (Find(tree, paragraph.Block) == _factor)
            {
                return;
            }

            var block = blocks.Separate(paragraph);
            if (StyleText.Find(block, PropertyName) is not null)
            {
                StyleText.Set(block, PropertyName, null);
            }

            if (Find(tree, block) != _factor)
            {
                StyleText.Force(block, PropertyName, FindValue(), () => Find(tree, block) == _factor);
            }
        });
    }

    // Text from some mail programs also has a height for each part of a line, and the largest one
    // counts.
    private static void RemoveInnerHeights(EditSession session, Paragraph paragraph)
    {
        foreach (var leaf in paragraph.Leaves)
        {
            if (leaf.ParentElement is not { } parent)
            {
                continue;
            }

            foreach (var element in session.Tree.GetInlines(parent))
            {
                StyleText.Set(element, PropertyName, null);
            }
        }
    }

    private string FindValue()
    {
        const string FromFont = "normal";
        return _factor?.ToString(CultureInfo.InvariantCulture) ?? FromFont;
    }
}
