using Std.Html.Css.Syntax;

namespace Std.Html.Style.Environment;

// Tells the sizes of characters, for units such as "ex" and "ch". The part that draws text derives from this class. This one
// has the values that CSS defines for the case that a font does not tell its sizes.
internal class FontMeasurer
{
    public static readonly FontMeasurer Default = new();

    private const float HalfSize = 0.5f;

    // The usual distance between lines, relative to the size of the font
    private const float UsualLineHeight = 1.15f;

    // The unit is "ex", "cap", "ch" or "ic".
    public virtual float GetUnitSize(FontStyleGroup font, CssUnit unit)
    {
        return unit is CssUnit.Ex or CssUnit.Ch
            ? font.FontSize * HalfSize
            : font.FontSize;
    }

    // The height of a line for "line-height: normal".
    public virtual float GetNormalLineHeight(FontStyleGroup font)
    {
        return font.FontSize * UsualLineHeight;
    }
}
