using HyperText.Layout.Formulas;
using HyperText.Layout.Geometry;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Tests;

// The font Ahem as a font for formulas. It lacks a table with sizes for them, and each operator has
// only one form.
internal sealed class AhemFormulaFont : FormulaFont
{
    // The font file contains this thickness for a line below the text.
    private const float ThicknessRatio = 0.02f;

    private readonly AhemFontProvider _provider;
    private readonly ComputedStyle _style;

    public override float UnderlineThickness => _style.Font.FontSize * ThicknessRatio;

    public AhemFormulaFont(AhemFontProvider provider, ComputedStyle style)
    {
        _provider = provider;
        _style = style;
    }

    public override float? FindConstant(FormulaConstant constant)
    {
        return null;
    }

    public override bool HasGlyph(int character)
    {
        return true;
    }

    public override float MeasureHeight(int character)
    {
        return MeasureText(char.ConvertFromUtf32(character), false).Height.ToSingle();
    }

    public override LineMetrics MeasureText(string text, bool isRightToLeft)
    {
        var ink = _provider.FindInk(_provider.Shape(text, 0, text.Length, _style, isRightToLeft));
        return new LineMetrics(-ink.Offset.Block, ink.Offset.Block + ink.Size.Block);
    }

    public override StretchedSymbol Stretch(int character, bool isVertical, bool isRightToLeft, float size)
    {
        var text = char.ConvertFromUtf32(character);
        var shape = _provider.Shape(text, 0, text.Length, _style, isRightToLeft);
        var metrics = MeasureText(text, isRightToLeft);
        return new StretchedSymbol(shape, shape.Width, metrics.Ascent.ToSingle(), metrics.Descent.ToSingle(), 0);
    }

    public override MinMaxSizes MeasureWidths(int character, bool isRightToLeft)
    {
        var text = char.ConvertFromUtf32(character);
        return new MinMaxSizes(LayoutUnit.FromPixels(_provider.Shape(text, 0, text.Length, _style, isRightToLeft).Width));
    }
}
