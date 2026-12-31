// Copyright (c) 2012 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Text;
using HarfBuzzSharp;

namespace HyperText.Fonts;

// Finds the glyphs of characters for HarfBuzz. Some characters count as missing although the font
// has a glyph, so that the next font of the text displays them: those outside of the range in the
// style sheet, and emoji that the font only has in the wrong form. Invisible selectors in the text
// choose between a simple sign and a colorful picture.
internal sealed class GlyphFinder
{
    // The number of the glyph for a wrong form. No font has as many glyphs.
    public const uint WrongForm = uint.MaxValue;

    private const uint TextSelector = 0xFE0E;
    private const uint PictureSelector = 0xFE0F;

    private readonly GlyphSizes _sizes;
    private readonly CharacterSet? _characters;
    private readonly EmojiStyle _style;

    // Whether the font contains colorful pictures.
    private readonly bool _hasColors;

    public GlyphFinder(GlyphSizes sizes, CharacterSet? characters, EmojiStyle style, bool hasColors)
    {
        _sizes = sizes;
        _characters = characters;
        _style = style;
        _hasColors = hasColors;
    }

    public int GetAdvance(uint glyph)
    {
        return glyph == WrongForm
            ? 0
            : _sizes.GetAdvance(glyph);
    }

    public int GetVerticalAdvance(uint glyph)
    {
        return glyph == WrongForm
            ? 0
            : _sizes.Vertical.GetAdvance(glyph);
    }

    public int GetVerticalOriginX(uint glyph)
    {
        return glyph == WrongForm
            ? 0
            : _sizes.Vertical.GetOriginX(glyph);
    }

    public int GetVerticalOriginY(uint glyph)
    {
        return glyph == WrongForm
            ? 0
            : _sizes.Vertical.GetOriginY(glyph);
    }

    // Finds a glyph in the font of HarfBuzz. The selector is zero if there is none after the
    // character.
    public bool FindGlyph(Font font, uint character, uint selector, out uint glyph)
    {
        glyph = 0;
        if (_characters is not null && !_characters.Contains((int)character))
        {
            return false;
        }

        if (_style is EmojiStyle.Any)
        {
            return selector == 0
                ? font.TryGetNominalGlyph(character, out glyph)
                : font.TryGetVariationGlyph(character, selector, out glyph);
        }

        if (selector != 0 && font.TryGetVariationGlyph(character, selector, out glyph))
        {
            return true;
        }

        var isEmoji = EmojiScanner.IsEmoji((int)character);
        var form = isEmoji && selector is not (TextSelector or PictureSelector)
            ? FindDefaultSelector((int)character)
            : selector;
        if (form == 0)
        {
            return selector == 0 && font.TryGetNominalGlyph(character, out glyph);
        }

        if (!isEmoji && !IsIdeographicSequence(character, form))
        {
            // The selector does not have a meaning here, and HarfBuzz ignores it.
            return false;
        }

        if (form != selector && font.TryGetVariationGlyph(character, form, out glyph))
        {
            return true;
        }

        if (!font.TryGetNominalGlyph(character, out glyph))
        {
            return false;
        }

        // Most fonts do not list their forms, so the kind of the font decides.
        var hasForm = form switch
        {
            TextSelector => !_hasColors,
            PictureSelector => _hasColors,
            _ => false,
        };
        if (!hasForm)
        {
            glyph = WrongForm;
        }

        return true;
    }

    // The selectors for ideographs, which choose between the forms of different countries.
    private static bool IsIdeographicSequence(uint character, uint selector)
    {
        const uint FirstSelector = 0xE0100;
        const uint LastSelector = 0xE01EF;
        return selector is >= FirstSelector and <= LastSelector
            && UnicodeFunctions.Default.GetScript((int)character) == Script.Han
            && new Rune(character).ToString().IsNormalized();
    }

    // The selector that applies if the text does not contain one, or zero if every form is right.
    private uint FindDefaultSelector(int character)
    {
        switch (_style)
        {
            case EmojiStyle.Any:
            case EmojiStyle.Selected:
                return 0;
            case EmojiStyle.Text:
                return TextSelector;
            case EmojiStyle.Picture:
                return PictureSelector;
            case EmojiStyle.Recommended:
                return EmojiScanner.IsPicture(character)
                    ? PictureSelector
                    : TextSelector;
            default:
                throw new InvalidOperationException($"The style {_style} is not defined.");
        }
    }
}
