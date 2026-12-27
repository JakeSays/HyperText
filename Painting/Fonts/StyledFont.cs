using System;
using System.Collections.Generic;
using HarfBuzzSharp;
using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Style;

namespace Std.Html.Painting.Fonts;

// All fonts for a style: those of the property "font-family", and others of the system for characters that these lack.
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
    private readonly FontSettings _settings;
    private readonly FontRendering _rendering;
    private readonly FontTraits _traits;
    private readonly float _size;
    private readonly bool _allowsSyntheticBold;
    private readonly bool _allowsSyntheticSlant;
    private readonly List<SizedFont> _families = [];
    private readonly Dictionary<FontFace, SizedFont> _fonts = [];
    private readonly Dictionary<FontFace, SizedFont> _smallFonts = [];
    private readonly Dictionary<(FontFace Face, bool IsSmall), SizedFont> _fallbacks = [];
    private string _firstFamily = "";

    // The first font, which defines the height of lines
    public SizedFont Primary => _families[0];

    public Feature[] Features { get; }

    public Language Language { get; }

    // The language of the document, or an empty text
    public string LanguageName { get; }

    // The number of fonts that the style lists
    public int FamilyCount => _families.Count;

    // Whether small letters have to become smaller capital ones, because the font does not have small capitals.
    public bool UsesSmallCapitals { get; }

    // Whether capital letters become smaller too.
    public bool HasSmallUppercase { get; }

    public StyledFont(FontLibrary library, FontSettings settings, FontRendering rendering, FontStyleGroup font)
    {
        _library = library;
        _settings = settings;
        _rendering = font.TextRendering is CssValueKeyword.Geometricprecision
            ? rendering.WithExactPositions()
            : rendering;
        _traits = FontTraits.Create(font);
        _allowsSyntheticBold = font.FontSynthesisWeight is CssValueKeyword.Auto;
        _allowsSyntheticSlant = font.FontSynthesisStyle is CssValueKeyword.Auto;

        // Chromium only uses two digits after the decimal point.
        _size = MathF.Truncate(font.FontSize * SizePrecision) / SizePrecision;
        Features = FontFeatures.Create(font);
        LanguageName = font.WebkitLocale is CssStringValue language
            ? language.Text
            : "";
        Language = LanguageName.Length == 0
            ? Language.Default
            : new Language(LanguageName);
        AddFamilies(font.FontFamily);
        var hasSmallLetters = font.FontVariantCaps is
            CssValueKeyword.SmallCaps or
            CssValueKeyword.AllSmallCaps or
            CssValueKeyword.PetiteCaps or
            CssValueKeyword.AllPetiteCaps;
        UsesSmallCapitals = hasSmallLetters && font.FontSynthesisSmallCaps is CssValueKeyword.Auto && !Primary.Face.HasSmallCapitals;
        HasSmallUppercase = font.FontVariantCaps is CssValueKeyword.AllSmallCaps or CssValueKeyword.AllPetiteCaps;
    }

    public SizedFont GetFamily(int index, bool isSmall)
    {
        return isSmall
            ? CreateFont(_families[index].Face, true)
            : _families[index];
    }

    // Finds another font of the system for a character. The regular font of the first family is better than another family if
    // only the bold or italic one lacks the character.
    public SizedFont? FindFallback(int character, bool isEmoji, bool isSmall)
    {
        // Every font defines the private characters differently, so those of another font would be wrong.
        if (!IsPublic(character))
        {
            return null;
        }

        if (!isEmoji && (_traits.IsItalic || _traits.Weight >= BoldThreshold))
        {
            var regularTraits = new FontTraits(RegularWeight, _traits.Width, false);
            if (_library.FindFamily(_firstFamily, regularTraits) is { } regularFace && regularFace.Typeface.ContainsGlyph(character))
            {
                return CreateFont(regularFace, isSmall);
            }
        }

        // Chromium looks for the emoji of a family instead of the character, because every font for emoji has it.
        const int FamilyEmoji = 0x1F46A;
        var usedCharacter = isEmoji
            ? FamilyEmoji
            : character;
        return _library.FindFallback(usedCharacter, _traits, LanguageName, isEmoji) is { } face
            ? CreateFallback(face, isSmall)
            : null;
    }

    // Chrome does not adapt these fonts to the density of the screen, which can change the height of a line.
    private SizedFont CreateFallback(FontFace face, bool isSmall)
    {
        if (!_fallbacks.TryGetValue((face, isSmall), out var font))
        {
            font = CreateFont(face, isSmall, _rendering.Unadapted);
            _fallbacks.Add((face, isSmall), font);
        }

        return font;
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

        Add(_library.FindFamily(_settings.Standard, _traits));
        if (_families.Count == 0)
        {
            Add(_library.GetDefaultFace(_traits));
        }
    }

    private void AddFamily(CssValue family)
    {
        var name = family switch
        {
            // This name also counts in quotation marks, in contrast to the other general ones.
            CssFontFamilyValue { Name: SystemInterfaceName } => _settings.SystemInterface,
            CssFontFamilyValue item => item.Name,
            CssKeywordValue item => _settings.GetFamily(item.Keyword),
            _ => throw new InvalidOperationException($"The value '{family}' is not a font."),
        };
        if (name.Length == 0)
        {
            return;
        }

        if (_firstFamily.Length == 0)
        {
            _firstFamily = name;
        }

        Add(_library.FindFamily(name, _traits));
    }

    private void Add(FontFace? face)
    {
        if (face is null)
        {
            return;
        }

        var font = CreateFont(face, false);
        if (!_families.Contains(font))
        {
            _families.Add(font);
        }
    }

    private SizedFont CreateFont(FontFace face, bool isSmall)
    {
        var fonts = isSmall
            ? _smallFonts
            : _fonts;
        if (!fonts.TryGetValue(face, out var font))
        {
            font = CreateFont(face, isSmall, _rendering);
            fonts.Add(face, font);
        }

        return font;
    }

    private SizedFont CreateFont(FontFace face, bool isSmall, FontRendering rendering)
    {
        var isBoldSynthetic = _allowsSyntheticBold && _traits.Weight > face.Typeface.FontWeight + SyntheticBoldDistance;
        var isSlantSynthetic = _allowsSyntheticSlant && _traits.IsItalic && !face.Typeface.IsItalic;
        var size = isSmall
            ? MathF.Round(_size * SmallCapitalSize, MidpointRounding.AwayFromZero)
            : _size;
        return new SizedFont(face, size, isBoldSynthetic, isSlantSynthetic, rendering);
    }
}
