using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Css;
using HyperText.Fonts.Formulas;
using HyperText.Fonts.Glyphs;
using HyperText.Fonts.Web;
using HyperText.Layout.Decorations;
using HyperText.Layout.Formulas;
using HyperText.Layout.Geometry;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Fonts;

// Provides the fonts of the system and of the message for the layout. Each document has its own
// provider, and all of them share the library.
internal sealed class SkiaFontProvider : FontProvider
{
    private const string Hyphen = "\u2010";
    private const string HyphenMinus = "-";
    private const string Ellipsis = "\u2026";
    private const string ThreeDots = "...";

    // The fonts of the system
    private readonly FontLibrary _library;

    // The fonts of the document, or null if its style sheets do not contain any
    private readonly WebFontCollection? _webFonts;
    private readonly FontSettings _settings;
    private readonly FontRendering _rendering;
    private readonly TextShaper _shaper;
    private readonly bool _keepsText;

    // Elements with the same font share the group of properties, so its identity is a fast key.
    private readonly Dictionary<FontStyleGroup, StyledFont> _fonts = new(ReferenceEqualityComparer.Instance);

    // The same for the fonts of formulas
    private readonly Dictionary<FontStyleGroup, SkiaFormulaFont> _formulaFonts = new(ReferenceEqualityComparer.Instance);

    // A PDF file needs the text of the glyphs, and the screen does not. The maximum is the number
    // of characters whose glyphs stay in memory for the next layout.
    public SkiaFontProvider(
        FontSettings? settings = null,
        FontRendering? rendering = null,
        WebFontCollection? webFonts = null,
        bool keepsText = false,
        int maximumCachedLength = ShapeCache.DefaultMaximumCharacterCount,
        FontLibrary? library = null)
    {
        _library = library ?? FontLibrary.Shared;
        _webFonts = webFonts;
        _keepsText = keepsText;
        _shaper = new TextShaper(keepsText, maximumCachedLength);
        _settings = settings ?? new FontSettings();
        _rendering = rendering ?? FontRendering.Default;
    }

    public StyledFont GetFont(FontStyleGroup group)
    {
        if (!_fonts.TryGetValue(group, out var font))
        {
            font = new StyledFont(_library, _webFonts, _settings, _rendering, group);
            _fonts.Add(group, font);
        }

        return font;
    }

    public override FontMetrics GetMetrics(ComputedStyle style)
    {
        var font = GetFont(style.Font);
        if (font.HasMissingFiles)
        {
            font.RequestFamily(' ');
        }

        return font.Primary.Metrics;
    }

    public override float GetTabSpaceWidth(ComputedStyle style)
    {
        return GetFont(style.Font).FindSpaceFont().Metrics.SpaceWidth;
    }

    public override ShapedText Shape(string text, int start, int end, ComputedStyle style, bool isRightToLeft, LineEdges edges = LineEdges.None)
    {
        return _shaper.Shape(text, start, end, GetFont(style.Font), FindOrientation(style), isRightToLeft, edges);
    }

    public override PaintRect FindInkBounds(ShapedText text)
    {
        return GlyphInk.FindBounds(text);
    }

    public override List<Vector2> FindIntersections(ShapedText text, float top, float bottom, bool includesIdeographs)
    {
        var result = new List<Vector2>();
        foreach (var block in GlyphBlock.GetBlocks(text))
        {
            // Chrome cannot compute the places of upright glyphs either.
            var isUpright = block.Pose is GlyphPose.Upright or GlyphPose.UprightSlanted;
            if (!isUpright && (includesIdeographs || !block.IsIdeographic))
            {
                result.AddRange(block.FindIntersections(top, bottom));
            }
        }

        return result;
    }

    public override bool HasNegativeSlant(ComputedStyle style)
    {
        return GetFont(style.Font).HasNegativeSlant;
    }

    public override void KeepShapes()
    {
        _shaper.KeepShapes();
    }

    public override float GetAutomaticSpacing(ComputedStyle style)
    {
        const int Ideograph = 0x6C34;
        const float Part = 8;
        var font = GetFont(style.Font).Primary;
        var glyph = font.SkiaFont.GetGlyph(Ideograph);
        var width = glyph == 0
            ? font.Size
            : font.GetAdvance(glyph) / (float)ShapedText.AdvancePartsPerPixel;
        return width / Part;
    }

    public override DecorationMetrics GetDecorationMetrics(ComputedStyle style)
    {
        return GetFont(style.Font).Primary.DecorationMetrics;
    }

    public override PunctuationKind GetPunctuationKind(ComputedStyle style, char character)
    {
        var font = GetFont(style.Font);
        var isUpright = FindOrientation(style) is not TextOrientation.Horizontal;
        return font.Primary.GetPunctuationSizes(isUpright, font.Language, font.LanguageName).GetKind(character);
    }

    public override string GetHyphen(ComputedStyle style)
    {
        return GetFont(style.Font).Primary.Contains(Hyphen[0])
            ? Hyphen
            : HyphenMinus;
    }

    public override string GetEllipsis(ComputedStyle style)
    {
        return GetFont(style.Font).Primary.Contains(Ellipsis[0])
            ? Ellipsis
            : ThreeDots;
    }

    public override EmphasisMark GetEmphasisMark(ComputedStyle style, string sign)
    {
        var marks = GetFont(style.Font).Marks;
        var orientation = FindOrientation(style);
        if (!marks.TryGetValue((sign, orientation), out var mark))
        {
            mark = CreateEmphasisMark(style, sign);
            marks.Add((sign, orientation), mark);
        }

        return mark;
    }

    public override FormulaFont GetFormulaFont(ComputedStyle style)
    {
        if (!_formulaFonts.TryGetValue(style.Font, out var font))
        {
            font = new SkiaFormulaFont(GetFont(style.Font), _shaper, _keepsText);
            _formulaFonts.Add(style.Font, font);
        }

        return font;
    }

    // The sign can be any text, but only its first glyph counts.
    private EmphasisMark CreateEmphasisMark(ComputedStyle style, string sign)
    {
        const float SizeFactor = 0.5f;
        if (sign.Length > 0)
        {
            foreach (var part in Shape(sign, 0, sign.Length, style, false).Parts)
            {
                if (part.Run.Font is SizedFont font && !part.Glyphs.IsEmpty)
                {
                    var markFont = font.Resize(MathF.Round(style.Font.FontSize * SizeFactor, MidpointRounding.AwayFromZero));
                    var glyph = part.Glyphs[0].Index;
                    return new EmphasisMark(
                        sign,
                        markFont.Metrics.GetSquareMetrics(false),
                        markFont,
                        markFont.Metrics,
                        glyph,
                        markFont.FindCenter(glyph),
                        part.Run.Pose);
                }
            }
        }

        return new EmphasisMark(sign, default);
    }

    private static TextOrientation FindOrientation(ComputedStyle style)
    {
        if (style.Text.WritingMode is not (CssValueKeyword.VerticalRl or CssValueKeyword.VerticalLr))
        {
            return TextOrientation.Horizontal;
        }

        return style.Text.TextOrientation switch
        {
            CssValueKeyword.Mixed => TextOrientation.Mixed,
            CssValueKeyword.Upright => TextOrientation.Upright,
            CssValueKeyword.Sideways => TextOrientation.Horizontal,
            _ => throw new InvalidOperationException("The value of the property \"text-orientation\" is not defined."),
        };
    }
}
