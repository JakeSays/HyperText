using System.Collections.Generic;
using HarfBuzzSharp;
using HyperText.Layout.Formulas;
using HyperText.Layout.Geometry;
using HyperText.Layout.Text;
using HyperText.Painting.Text;
using SkiaSharp;

namespace HyperText.Painting.Fonts.Formulas;

// The first font of a style for the layout of formulas.
internal sealed class SkiaFormulaFont : FormulaFont
{
    private readonly StyledFont _styledFont;
    private readonly SizedFont _font;
    private readonly TextShaper _shaper;
    private readonly FormulaTable? _table;

    // Whether the symbols remember their text, for a PDF file.
    private readonly bool _keepsText;

    // The forms of the operators so far. The layout needs those of each operator several times.
    private readonly Dictionary<(int Character, bool IsVertical, bool IsRightToLeft), OperatorGlyphs> _operators = [];

    public override float UnderlineThickness => _font.UnderlineThickness ?? 0;

    public SkiaFormulaFont(StyledFont font, TextShaper shaper, bool keepsText)
    {
        _styledFont = font;
        _font = font.Primary;
        _shaper = shaper;
        _keepsText = keepsText;
        _table = FormulaTable.Create(_font.Face, _font.Size);
    }

    public override float? FindConstant(FormulaConstant constant)
    {
        return _table?.GetConstant(constant);
    }

    public override bool HasGlyph(int character)
    {
        return _font.Contains(character);
    }

    public override float MeasureHeight(int character)
    {
        var bounds = new SKRect[1];
        _font.SkiaFont.GetGlyphWidths([_font.SkiaFont.GetGlyph(character)], new float[1], bounds);
        return bounds[0].Height;
    }

    public override LineMetrics MeasureText(string text, bool isRightToLeft)
    {
        // A break of a line is only a space here, although some fonts have a glyph for it.
        var line = text.Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ').Replace('\f', ' ');
        var shape = _shaper.Shape(line, 0, line.Length, _styledFont, TextOrientation.Horizontal, isRightToLeft);
        var bounds = GlyphInk.FindBounds(shape);
        return new LineMetrics(LayoutUnit.FromPixels(-bounds.Top), LayoutUnit.FromPixels(bounds.Bottom));
    }

    public override StretchedSymbol Stretch(int character, bool isVertical, bool isRightToLeft, float size)
    {
        return GetOperator(character, isVertical, isRightToLeft).Stretch(size);
    }

    public override MinMaxSizes MeasureWidths(int character, bool isRightToLeft)
    {
        return GetOperator(character, true, isRightToLeft).MeasureWidths();
    }

    private OperatorGlyphs GetOperator(int character, bool isVertical, bool isRightToLeft)
    {
        var key = (character, isVertical, isRightToLeft);
        if (!_operators.TryGetValue(key, out var glyphs))
        {
            var text = _keepsText
                ? char.ConvertFromUtf32(character)
                : null;
            glyphs = new OperatorGlyphs(_font, _table, FindGlyph(character, isRightToLeft), text, isVertical, isRightToLeft);
            _operators.Add(key, glyphs);
        }

        return glyphs;
    }

    // In a formula from right to left, many operators have a glyph that looks the other way round. HarfBuzz knows where the font contains it.
    private ushort FindGlyph(int character, bool isRightToLeft)
    {
        var usualGlyph = _font.SkiaFont.GetGlyph(character);
        if (!isRightToLeft)
        {
            return usualGlyph;
        }

        using var buffer = new Buffer();
        buffer.Direction = Direction.RightToLeft;
        buffer.Script = Script.Parse("Zmth");
        buffer.AddUtf16(char.ConvertFromUtf32(character));
        _font.ShapeWithAllCharacters(buffer);
        var glyphs = buffer.GetGlyphInfoSpan();
        return glyphs.IsEmpty
            ? usualGlyph
            : (ushort)glyphs[0].Codepoint;
    }
}
