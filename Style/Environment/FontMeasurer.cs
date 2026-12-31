using HyperText.Css.Syntax;
using HyperText.Style.Formulas;

namespace HyperText.Style.Environment;

// Measures the sizes of characters, for units such as "ex" and "ch". The part that draws text
// derives from this class. This one has the values that CSS defines for the case that a font does
// not contain its sizes.
internal class FontMeasurer
{
    public static readonly FontMeasurer Default = new();

    private const float HalfSize = 0.5f;

    // The usual distance between lines, relative to the size of the font
    private const float UsualLineHeight = 1.15f;

    // The unit is "ex", "cap", "ch" or "ic". The last two are heights if the letters are upright in
    // vertical lines.
    public virtual float GetUnitSize(FontStyleGroup font, CssUnit unit, bool hasUprightLetters)
    {
        return unit is CssUnit.Ex || (unit is CssUnit.Ch && !hasUprightLetters)
            ? font.FontSize * HalfSize
            : font.FontSize;
    }

    // The height of a line for "line-height: normal".
    public virtual float GetNormalLineHeight(FontStyleGroup font)
    {
        return font.FontSize * UsualLineHeight;
    }

    // The size of indices and exponents, or null if the font is not one for formulas.
    public virtual ScriptScale? FindScriptScale(FontStyleGroup font)
    {
        return null;
    }
}
