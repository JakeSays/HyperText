using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Values;
using HyperText.Style.Cascade;
using HyperText.Style.Values;

namespace HyperText.Style;

// The look of selected text that a document defines with "::selection". A descendant of an element
// has the same look if the document does not define another one for it.
internal sealed class SelectionStyle
{
    // Whether the document defines a color. The usual colors of the selection do not have any
    // effect then.
    public bool HasColors { get; private set; }

    // The color of the text, or null if it does not change
    public CssColor? TextColor { get; private set; }

    // The color behind the text. It can depend on the color of the text.
    public StyleColor BackgroundColor { get; private set; }

    // The line that only selected text has, or null
    public TextDecoration? Decoration { get; private set; }

    // The value of the property "text-shadow". Shadows of text that is not selected do not count.
    public CssValue Shadow { get; private set; } = CssKeywordValue.Create(CssValueKeyword.None);

    // The colors for text in an SVG image, or null if they do not change. Such text does not have
    // any of the other colors.
    public CssValue? Fill { get; private set; }

    public CssValue? Stroke { get; private set; }

    // Whether selected text looks different, apart from the area behind it.
    public bool ChangesText => TextColor is not null || Decoration is not null || Shadow is not CssKeywordValue;

    private SelectionStyle()
    {
    }

    // The style contains the values, and the blocks show which of them the document defines. The
    // parent is that of the element around this one, or null.
    public static SelectionStyle Create(ComputedStyle style, List<MatchedBlock> blocks, SelectionStyle? parent)
    {
        var result = parent is null
            ? new SelectionStyle()
            : (SelectionStyle)parent.MemberwiseClone();
        foreach (var block in blocks)
        {
            foreach (var declaration in block.Block.Declarations)
            {
                result.Apply(declaration.Property, declaration.Value, style);
            }
        }

        return result;
    }

    private void Apply(CssPropertyId property, CssValue value, ComputedStyle style)
    {
        var isInherited = value is CssKeywordValue { Keyword: CssValueKeyword.Inherit or CssValueKeyword.Unset or CssValueKeyword.Currentcolor };
        switch (property)
        {
            case CssPropertyId.Color:
                HasColors = true;
                if (!isInherited)
                {
                    TextColor = style.TextColor;
                }

                break;
            case CssPropertyId.BackgroundColor:
                HasColors = true;
                BackgroundColor = style.Background.BackgroundColor;
                break;
            case CssPropertyId.TextDecorationLine:
                Decoration = style.Decoration.TextDecorationLine is StyleTextLines.None
                    ? null
                    : style.Text.Decorations[^1];
                break;
            case CssPropertyId.TextShadow when !isInherited:
                Shadow = style.Text.TextShadow;
                break;
            case CssPropertyId.Fill:
                Fill = style.Shape.Fill;
                break;
            case CssPropertyId.Stroke:
                Stroke = style.Shape.Stroke;
                break;
            default:
                // The other properties do not change selected text.
                break;
        }
    }
}
