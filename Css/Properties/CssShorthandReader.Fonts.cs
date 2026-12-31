// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The property "font" and its relatives.
internal sealed partial class CssShorthandReader
{
    private bool ReadFont()
    {
        var systemFont = _values.ReadKeyword(
            CssValueKeyword.Caption,
            CssValueKeyword.Icon,
            CssValueKeyword.Menu,
            CssValueKeyword.MessageBox,
            CssValueKeyword.SmallCaption,
            CssValueKeyword.StatusBar,
            CssValueKeyword.WebkitMiniControl,
            CssValueKeyword.WebkitSmallControl,
            CssValueKeyword.WebkitControl);
        if (systemFont is null)
        {
            return ReadCustomFont();
        }

        // The theme of the host defines all parts of such a font.
        AddAll(_shorthand, new CssSystemFontValue(systemFont.Keyword));
        return true;
    }

    // Reads "italic small-caps bold condensed 12px/1.5 serif". Only the size and the family are
    // necessary.
    private bool ReadCustomFont()
    {
        // Up to four words in any order can precede the size. Each of them can be "normal".
        const int WordCount = 4;
        CssValue? style = null;
        CssKeywordValue? caps = null;
        CssValue? weight = null;
        CssKeywordValue? stretch = null;
        for (var i = 0; i < WordCount && !_stream.IsAtEnd; i++)
        {
            if (_values.SkipKeyword(CssValueKeyword.Normal))
            {
                continue;
            }

            if (style is null && _values.PeekKeyword() is CssValueKeyword.Italic or CssValueKeyword.Oblique)
            {
                style = _values.ReadFontStyle();
                if (style is null)
                {
                    return false;
                }

                continue;
            }

            if (caps is null)
            {
                caps = _values.ReadKeyword(CssValueKeyword.SmallCaps);
                if (caps is not null)
                {
                    continue;
                }
            }

            if (weight is null)
            {
                weight = _values.ReadFontWeight();
                if (weight is not null)
                {
                    continue;
                }
            }

            if (stretch is not null)
            {
                break;
            }

            stretch = _values.ReadFontStretchKeyword();
            if (stretch is null)
            {
                break;
            }
        }

        if (_values.ReadFontSize(false) is not { } size || _stream.IsAtEnd)
        {
            return false;
        }

        CssValue? lineHeight = Normal;
        if (_values.SkipSlash())
        {
            lineHeight = _values.ReadLineHeight();
        }

        if (lineHeight is null || _values.ReadFontFamily() is not { } family)
        {
            return false;
        }

        Add(CssPropertyId.FontStyle, style ?? Normal);
        Add(CssPropertyId.FontVariantCaps, caps ?? Normal);
        Add(CssPropertyId.FontVariantLigatures, Normal);
        Add(CssPropertyId.FontVariantNumeric, Normal);
        Add(CssPropertyId.FontVariantEastAsian, Normal);
        Add(CssPropertyId.FontVariantAlternates, Normal);
        Add(CssPropertyId.FontSizeAdjust, None);
        Add(CssPropertyId.FontLanguageOverride, Normal);
        Add(CssPropertyId.FontKerning, Automatic);
        Add(CssPropertyId.FontOpticalSizing, Automatic);
        Add(CssPropertyId.FontFeatureSettings, Normal);
        Add(CssPropertyId.FontVariationSettings, Normal);
        Add(CssPropertyId.FontVariantPosition, Normal);
        Add(CssPropertyId.FontVariantEmoji, Normal);
        Add(CssPropertyId.FontWeight, weight ?? Normal);
        Add(CssPropertyId.FontStretch, stretch ?? Normal);
        Add(CssPropertyId.FontSize, size);
        Add(CssPropertyId.LineHeight, lineHeight);
        Add(CssPropertyId.FontFamily, family);
        return true;
    }

    private bool ReadFontVariant()
    {
        if (_values.ReadKeyword(CssValueKeyword.Normal, CssValueKeyword.None) is { } keyword)
        {
            AddAll(_shorthand, Normal);
            var index = _output.FindLastIndex(declaration => declaration.Property is CssPropertyId.FontVariantLigatures);
            _output[index] = new CssDeclaration(CssPropertyId.FontVariantLigatures, keyword, false, _shorthand);
            return true;
        }

        if (_values.ReadFontVariants() is not { } values)
        {
            return false;
        }

        foreach (var property in CssProperties.GetLonghands(_shorthand))
        {
            Add(property, CollectionExtensions.GetValueOrDefault<CssPropertyId, CssValue>(values, property, Normal));
        }

        return true;
    }

    // The words stand for the styles that a browser can imitate if the font does not have them.
    private bool ReadFontSynthesis()
    {
        if (_values.SkipKeyword(CssValueKeyword.None))
        {
            AddAll(_shorthand, None);
            return true;
        }

        var allowsWeight = false;
        var allowsStyle = false;
        var allowsSmallCaps = false;
        while (_values.ReadKeyword(CssValueKeyword.Weight, CssValueKeyword.Style, CssValueKeyword.SmallCaps) is { } keyword)
        {
            ref var isAllowed = ref allowsWeight;
            if (keyword.Keyword is CssValueKeyword.Style)
            {
                isAllowed = ref allowsStyle;
            }
            else if (keyword.Keyword is CssValueKeyword.SmallCaps)
            {
                isAllowed = ref allowsSmallCaps;
            }

            if (isAllowed)
            {
                return false;
            }

            isAllowed = true;
        }

        if (!allowsWeight && !allowsStyle && !allowsSmallCaps)
        {
            return false;
        }

        AddSynthesis(CssPropertyId.FontSynthesisWeight, allowsWeight);
        AddSynthesis(CssPropertyId.FontSynthesisStyle, allowsStyle);
        AddSynthesis(CssPropertyId.FontSynthesisSmallCaps, allowsSmallCaps);
        return true;
    }

    private void AddSynthesis(CssPropertyId property, bool isAllowed)
    {
        var value = isAllowed
            ? Automatic
            : None;
        Add(property, value);
    }
}
