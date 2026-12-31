using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HarfBuzzSharp;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Fonts.Web;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Fonts;

// All fonts for a style: those of the property "font-family", and others of the system for
// characters that these lack.
internal sealed class StyledFont
{
    private const float SizePrecision = 100;

    // A font looks bold if its weight is at least this far below the one of the style.
    private const int SyntheticBoldDistance = 200;
    private const int RegularWeight = 400;
    private const int BoldThreshold = 600;

    private const string SystemInterfaceName = "system-ui";

    // The size of small capital letters, relative to the usual ones
    private const float SmallCapitalSize = 0.7f;

    private readonly FontLibrary _library;
    private readonly WebFontCollection? _webFonts;
    private readonly FontSettings _settings;
    private readonly FontRendering _rendering;
    private readonly FontStyleGroup _style;
    private readonly FontTraits _traits;
    private readonly FontScript _script;
    private readonly float _size;
    private readonly bool _allowsSyntheticBold;
    private readonly bool _allowsSyntheticSlant;
    private readonly bool _isMonospace;
    private readonly FeatureSet _features;
    private readonly SizeAdjustment? _sizeAdjustment;
    private readonly List<FontCandidate> _candidates = [];

    // The fonts that are installed. Two families can be the same font, and it only appears once in
    // the list then.
    private readonly Dictionary<FontFace, FontCandidate> _installedFonts = [];
    private readonly Dictionary<FontCandidate, SizedFont> _fonts = [];
    private readonly Dictionary<FontFace, SizedFont> _fallbacks = [];

    // The same fonts in the size for small capital letters
    private readonly Dictionary<SizedFont, SizedFont> _smallFonts = [];
    private readonly Dictionary<(FontFace Face, Script Script), SmallCapitals> _capitals = [];

    // The first family of the style, which can also be a general name such as "serif"
    private string? _firstFamily;
    private Language? _koreanLanguage;

    // The first font, which defines the height of lines
    public SizedFont Primary { get; }

    public Language Language { get; }

    // The same language for text with the Korean features of a font, although HarfBuzz does not use
    // its own rules for Korean then
    public Language KoreanLanguage => _koreanLanguage ??= CreateKoreanLanguage();

    // The language of the document, or an empty text
    public string LanguageName { get; }

    // Whether emoji that lack a selector are simple signs or colorful pictures. The default is that
    // every font fits.
    public EmojiStyle EmojiStyle { get; }

    // The number of fonts that the style lists
    public int FamilyCount => _candidates.Count;

    // Whether the host still has to deliver some of the fonts.
    public bool HasMissingFiles { get; private set; }

    // Whether the angle of the letters is negative. Chrome only creates such letters in vertical
    // lines.
    public bool HasNegativeSlant { get; }

    // Whether punctuation marks beside each other can lose the empty half of their square, as in
    // "」、".
    public bool AllowsNarrowPunctuation { get; }

    // The marks for the property "text-emphasis" that a text has needed so far
    public Dictionary<(string Sign, TextOrientation Orientation), EmphasisMark> Marks { get; } = [];

    public StyledFont(FontLibrary library, WebFontCollection? webFonts, FontSettings settings, FontRendering rendering, FontStyleGroup font)
    {
        _library = library;
        _webFonts = webFonts;
        _settings = settings;
        _style = font;
        _rendering = font.TextRendering is CssValueKeyword.Geometricprecision
            ? rendering.WithExactPositions()
            : rendering;
        _traits = FontTraits.Create(font);
        _allowsSyntheticBold = font.FontSynthesisWeight is CssValueKeyword.Auto;
        _allowsSyntheticSlant = font.FontSynthesisStyle is CssValueKeyword.Auto;
        HasNegativeSlant = FontRequest.Create(font).Slant < 0;
        AllowsNarrowPunctuation = font.TextSpacingTrim is not CssValueKeyword.SpaceAll;

        _isMonospace = IsMonospace(font.FontFamily);
        _size = font.FontSize;
        _features = FontFeatures.Create(font);
        LanguageName = font.WebkitLocale is CssStringValue language
            ? language.Text
            : "";
        _script = FontScripts.Find(LanguageName);
        Language = CreateLanguage(font.FontLanguageOverride);
        EmojiStyle = font.FontVariantEmoji switch
        {
            CssValueKeyword.Text => EmojiStyle.Text,
            CssValueKeyword.Emoji => EmojiStyle.Picture,
            CssValueKeyword.Unicode => EmojiStyle.Recommended,
            _ => EmojiStyle.Any,
        };
        AddFamilies(font.FontFamily);
        var primary = FindCandidate(' ');
        _sizeAdjustment = SizeAdjustment.Create(font.FontSizeAdjust, _size, size => CreateAdjustedFont(primary, size));
        Primary = GetFont(primary);
    }

    public FontCandidate GetCandidate(int index)
    {
        return _candidates[index];
    }

    // The result is null while the host still has to deliver the font.
    public SizedFont? GetFamily(int index)
    {
        return _candidates[index].Face is null
            ? null
            : GetFont(_candidates[index]);
    }

    // How one of the fonts displays small capital letters of a script. The result is null if the
    // style only has usual letters.
    public SmallCapitals? GetCapitals(FontFace face, Script script)
    {
        if (_style.FontVariantCaps is CssValueKeyword.Normal)
        {
            return null;
        }

        if (!_capitals.TryGetValue((face, script), out var capitals))
        {
            capitals = new SmallCapitals(face, script, _style.FontVariantCaps, _style.FontSynthesisSmallCaps is CssValueKeyword.Auto);
            _capitals.Add((face, script), capitals);
        }

        return capitals;
    }

    // One of the fonts in the size for small capital letters, which only depends on the style, as
    // in Chrome.
    public SizedFont GetSmallFont(SizedFont font)
    {
        if (!_smallFonts.TryGetValue(font, out var smallFont))
        {
            smallFont = font.Resize(MathF.Round(_size * SmallCapitalSize, MidpointRounding.AwayFromZero));
            _smallFonts.Add(font, smallFont);
        }

        return smallFont;
    }

    // The first available font of the style that is for a character, even if its file lacks the
    // character
    public SizedFont FindFamily(int character)
    {
        return GetFont(FindCandidate(character));
    }

    // The first font that contains a space
    public SizedFont FindSpaceFont()
    {
        if (Primary.Contains(' '))
        {
            return Primary;
        }

        foreach (var candidate in _candidates)
        {
            if (candidate.Face is not null && candidate.IsFor(' ') && GetFont(candidate) is var font && font.Contains(' '))
            {
                return font;
            }
        }

        return Primary;
    }

    // The height of the lines depends on the first font, even if there is not any text.
    public void RequestFamily(int character)
    {
        foreach (var candidate in _candidates)
        {
            if (!candidate.IsFor(character))
            {
                continue;
            }

            candidate.Request();
            return;
        }
    }

    // Finds another font of the system for a character. The regular font of the first family is
    // better than another family if only the bold or italic one lacks the character.
    public SizedFont? FindFallback(int character, bool isEmoji)
    {
        // Every font defines the private characters differently, so those of another font would be
        // wrong.
        if (!IsPublic(character))
        {
            return null;
        }

        if (!isEmoji && (_traits.IsItalic || _traits.Weight >= BoldThreshold) && _firstFamily is not null)
        {
            var regularTraits = new FontTraits(RegularWeight, _traits.Width, false);
            if (_library.FindFamily(_firstFamily, regularTraits) is { } regularFace && regularFace.Typeface.ContainsGlyph(character))
            {
                return GetFont(GetInstalledFont(regularFace, _firstFamily));
            }
        }

        // Chromium looks for the emoji of a family instead of the character, because every font for
        // emoji has it.
        const int FamilyEmoji = 0x1F46A;
        var usedCharacter = isEmoji
            ? FamilyEmoji
            : character;
        var family = OperatingSystem.IsWindows()
            ? _firstFamily ?? ""
            : "";
        var request = new FallbackRequest(usedCharacter, _traits, LanguageName, isEmoji, _isMonospace, family);
        return _library.FindFallback(request) is { } face
            ? GetFallback(face)
            : null;
    }

    // The preferred kind of letters follows from the last general family of a style.
    private static bool IsMonospace(CssValue families)
    {
        var values = families is CssListValue list
            ? list.Values
            : [families];
        for (var i = values.Length - 1; i >= 0; i--)
        {
            if (values[i] is CssKeywordValue family)
            {
                return family.Keyword is CssValueKeyword.Monospace;
            }
        }

        return false;
    }

    private static bool IsPublic(int character)
    {
        const int FirstPrivate = 0xE000;
        const int LastPrivate = 0xF8FF;
        const int FirstPrivatePlane = 0xF0000;
        const int FirstUndefined = 0xFDD0;
        const int LastUndefined = 0xFDEF;

        // The last two numbers of every plane are never characters.
        const int PlaneEnd = 0xFFFE;
        return character is not ((>= FirstPrivate and <= LastPrivate) or >= FirstPrivatePlane or (>= FirstUndefined and <= LastUndefined))
            && (character & PlaneEnd) != PlaneEnd;
    }

    // Chrome does not adapt these fonts to the density of the screen, which can change the height
    // of a line.
    private SizedFont GetFallback(FontFace face)
    {
        if (!_fallbacks.TryGetValue(face, out var font))
        {
            var size = _sizeAdjustment?.FirstSize ?? _size;
            var variant = _webFonts?.FindVariant(face, face.Typeface.FamilyName, _style) ?? face;
            font = new SizedFont(variant, Truncate(size), CreateAdjustment(face, []), _features, _rendering.Unadapted);
            _fallbacks.Add(face, font);
        }

        return font;
    }

    // Some languages have other letters or ligatures. The property "font-language-override"
    // contains the name of a language in font files, and HarfBuzz expects it as a hexadecimal
    // number.
    private Language CreateLanguage(CssValue languageOverride)
    {
        const string OverridePrefix = "x-hbot-";
        if (languageOverride is CssStringValue name)
        {
            return new Language(FormattableString.Invariant($"{OverridePrefix}{(uint)Tag.Parse(name.Text):x8}"));
        }

        return LanguageName.Length == 0
            ? Language.Default
            : new Language(LanguageName);
    }

    // HarfBuzz reads the script for the search in the font from the private part of a language,
    // which starts with "x".
    private Language CreateKoreanLanguage()
    {
        const string PrivateStart = "x-";
        const string PrivatePart = "-x-";
        const string KoreanScript = "hbschang";

        // The default language of the system lacks a name here.
        if (Language.Name is not { Length: > 0 } name)
        {
            return new Language(PrivateStart + KoreanScript);
        }

        var separator = name.StartsWith(PrivateStart, StringComparison.Ordinal) || name.Contains(PrivatePart, StringComparison.Ordinal)
            ? "-"
            : PrivatePart;
        return new Language(name + separator + KoreanScript);
    }

    private void AddFamilies(CssValue families)
    {
        if (families is CssListValue list)
        {
            foreach (var family in list.Values)
            {
                AddFamily(family);
            }
        }
        else
        {
            AddFamily(families);
        }

        var standard = FindInstalled(CssValueKeyword.Initial);
        Add(_library.FindFamily(standard, _traits), standard);
        if (_installedFonts.Count == 0)
        {
            Add(_library.GetDefaultFace(_traits), "");
        }
    }

    private void AddFamily(CssValue family)
    {
        var name = family switch
        {
            // This name also counts in quotation marks, in contrast to the other general ones.
            CssFontFamilyValue { Name: SystemInterfaceName } => _settings.SystemInterface,
            CssFontFamilyValue item => item.Name,
            CssKeywordValue item => FindInstalled(item.Keyword),
            _ => throw new InvalidOperationException($"The value '{family}' is not a font."),
        };
        if (_firstFamily is null && name.Length > 0)
        {
            // As in Chrome, the system searches for a name such as "sans-serif" here, although its
            // result can differ from the font of the settings. Windows does not have such families.
            _firstFamily = family is CssKeywordValue { Keyword: not (CssValueKeyword.Initial or CssValueKeyword.WebkitBody) }
                ? family.ToString()
                : name;
        }

        if (family is CssFontFamilyValue && _webFonts?.FindCandidates(name, _style, _size) is { Count: > 0 } candidates)
        {
            _candidates.AddRange(candidates);
            HasMissingFiles |= candidates.Exists(static candidate => candidate.Face is null);
        }
        else if (name.Length > 0)
        {
            Add(_library.FindFamily(name, _traits), name);
        }
    }

    // The font for one of the general families. It depends on the language of the text. If none of
    // the fonts is installed, the first one counts.
    private string FindInstalled(CssValueKeyword name)
    {
        var families = _settings.GetFamilies(name, _script);
        if (families.Length > 1)
        {
            foreach (var family in families)
            {
                if (_library.FindFamily(family, _traits) is not null)
                {
                    return family;
                }
            }
        }

        return families[0];
    }

    private void Add(FontFace? face, string family)
    {
        if (face is not null && !_installedFonts.ContainsKey(face))
        {
            _candidates.Add(GetInstalledFont(face, family));
        }
    }

    private FontCandidate GetInstalledFont(FontFace face, string family)
    {
        if (!_installedFonts.TryGetValue(face, out var candidate))
        {
            var alternates = _webFonts?.Alternates ?? FontAlternates.Empty;
            var variant = _webFonts?.FindVariant(face, family, _style) ?? face;
            candidate = new FontCandidate(variant, CreateAdjustment(face, alternates.FindFeatures(family, _style.FontVariantAlternates)));
            _installedFonts.Add(face, candidate);
        }

        return candidate;
    }

    // Chrome only creates slanted letters for the usual angle, and not for others.
    private FontAdjustment CreateAdjustment(FontFace face, ImmutableArray<Feature> features)
    {
        var isBoldSynthetic = _allowsSyntheticBold && NeedsSyntheticBold(face.Typeface.FontWeight);
        var isSlantSynthetic = _allowsSyntheticSlant
            && FontRequest.Create(_style).Slant == FontRequest.ItalicSlant
            && !face.Typeface.IsItalic;
        return new FontAdjustment(isBoldSynthetic, isSlantSynthetic, features: features);
    }

    // Chrome has another rule for the fonts of Windows.
    private bool NeedsSyntheticBold(int fontWeight)
    {
        return OperatingSystem.IsWindows()
            ? _traits.Weight >= BoldThreshold && fontWeight < BoldThreshold
            : _traits.Weight > fontWeight + SyntheticBoldDistance;
    }

    // The first available font that is for a character. If there is none, any other one is better
    // than nothing.
    private FontCandidate FindCandidate(int character)
    {
        return _candidates.Find(candidate => candidate.Face is not null && candidate.IsFor(character))
            ?? _candidates.Find(static candidate => candidate.Face is not null)!;
    }

    private SizedFont GetFont(FontCandidate candidate)
    {
        if (!_fonts.TryGetValue(candidate, out var font))
        {
            font = CreateAdjustedFont(candidate, _sizeAdjustment?.FirstSize ?? _size);

            // The property "font-size-adjust" replaces the factor of a style sheet.
            if (_sizeAdjustment is not null)
            {
                font = CreateFont(candidate, _sizeAdjustment.FindSize(font));
            }

            _fonts.Add(candidate, font);
        }

        return font;
    }

    // Applies the factor for the size that a rule "@font-face" can have.
    private SizedFont CreateAdjustedFont(FontCandidate candidate, float size)
    {
        return CreateFont(candidate, size * candidate.Adjustment.SizeFactor);
    }

    private SizedFont CreateFont(FontCandidate candidate, float size)
    {
        return new SizedFont(candidate.Face!, Truncate(size), candidate.Adjustment, _features, _rendering);
    }

    // Chromium only uses two digits after the decimal point. This must happen only once: 18.71
    // would become 18.7 the second time, because no binary number is exactly 18.71.
    private static float Truncate(float size)
    {
        return MathF.Truncate(size * SizePrecision) / SizePrecision;
    }
}
