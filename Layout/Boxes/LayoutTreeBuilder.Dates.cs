using System;
using System.Collections.Immutable;
using HyperText.Css.Selectors;
using HyperText.Dom.Elements;
using HyperText.Layout.Blocks;
using HyperText.Layout.Forms;
using HyperText.Style;

namespace HyperText.Layout.Boxes;

// Creates the content of fields for dates and times.
internal sealed partial class LayoutTreeBuilder
{
    // The padding on both sides of each part
    private const float DatePartPadding = 2;

    private void AddDateField(InputElement input, ElementStyle style, LayoutBlock box)
    {
        box.Traits = new FieldTraits
        {
            Alignment = ContentAlignment.UnsafeCenter,
            KeepsBaseline = true,
        };
        var container = new LayoutBlock(_tree, input, _tree.Styles.CreateDateContainer(box.Style), LayoutBoxKind.Flex, CssPseudoElement.InnerElement)
        {
            Parent = box,
        };
        var parts = DateFieldFormat.CreateParts(input, _tree.Texts);
        if (style.FindInnerElement(PartNames.DateEditor) is { } editorStyle)
        {
            var width = MeasureDate(parts, editorStyle);
            AddPart(input, _tree.Styles.CreateWithInlineSize(editorStyle, width), PartNames.DateEditor, container, editor =>
            {
                AddPart(input, style, PartNames.DateParts, editor, wrapper => AddDateParts(parts, input, style, wrapper));
            });
        }

        AddPart(input, style, PartNames.PickerIndicator, container);
        box.Add(container);
    }

    private void AddDateParts(ImmutableArray<DateFieldPart> parts, InputElement input, ElementStyle style, LayoutContainer wrapper)
    {
        foreach (var part in parts)
        {
            AddPart(input, style, part.Name, wrapper, container => container.Add(new LayoutText(_tree, null, container.Style, part.Text)));
        }
    }

    // Each part needs room for its widest text, so that the field does not change when the user
    // edits it.
    private float MeasureDate(ImmutableArray<DateFieldPart> parts, ComputedStyle style)
    {
        var width = 0f;
        foreach (var part in parts)
        {
            var partWidth = CharacterWidths.Measure(_tree.Fonts, style, part.Text);
            foreach (var alternative in part.Alternatives)
            {
                partWidth = MathF.Max(partWidth, CharacterWidths.Measure(_tree.Fonts, style, alternative));
            }

            width += partWidth;
            if (!part.IsLiteral)
            {
                // As in Chromium, this does not depend on the property "zoom".
                width += DatePartPadding * _tree.PageScale;
            }
        }

        return MathF.Ceiling(width);
    }
}
