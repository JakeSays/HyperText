// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Fonts and text
internal sealed partial class CssShorthandBuilder
{
    // The shorthand resets these properties, but its text cannot contain them.
    private static readonly ImmutableArray<CssPropertyId> ResetFontProperties =
    [
        CssPropertyId.FontVariantLigatures,
        CssPropertyId.FontVariantNumeric,
        CssPropertyId.FontVariantEastAsian,
        CssPropertyId.FontVariantAlternates,
        CssPropertyId.FontVariantPosition,
        CssPropertyId.FontVariantEmoji,
        CssPropertyId.FontFeatureSettings,
        CssPropertyId.FontVariationSettings,
        CssPropertyId.FontLanguageOverride,
        CssPropertyId.FontOpticalSizing,
        CssPropertyId.FontSizeAdjust,
        CssPropertyId.FontKerning,
    ];

    private CssListValue? BuildFont()
    {
        // The text can only contain a few values of these two properties.
        var capitals = Read(CssPropertyId.FontVariantCaps);
        if (!HaveInitialValues(ResetFontProperties)
            || capitals is not CssKeywordValue { Keyword: CssValueKeyword.Normal or CssValueKeyword.SmallCaps }
            || FindStretch() is not { } stretch)
        {
            return null;
        }

        var values = ImmutableArray.CreateBuilder<CssValue>();
        AddUnlessNormal(values, Read(CssPropertyId.FontStyle));
        AddUnlessNormal(values, capitals);
        const double NormalWeight = 400;
        var weight = Read(CssPropertyId.FontWeight);
        if (weight is not CssNumericValue { Number: NormalWeight })
        {
            AddUnlessNormal(values, weight);
        }

        AddUnlessNormal(values, CssKeywordValue.Create(stretch));
        var size = Read(CssPropertyId.FontSize);
        var lineHeight = Read(CssPropertyId.LineHeight);
        var usedSize = IsKeyword(lineHeight, CssValueKeyword.Normal)
            ? size
            : JoinWithSlashes([size, lineHeight]);
        values.Add(usedSize);
        values.Add(Read(CssPropertyId.FontFamily));
        return JoinWithSpaces(values.DrainToImmutable());
    }

    // The shorthand only allows the keywords. The computed value is always a percentage.
    private CssValueKeyword? FindStretch()
    {
        const float FullPercentage = 100;
        return Read(CssPropertyId.FontStretch) switch
        {
            CssKeywordValue keyword => keyword.Keyword,
            CssNumericValue { Unit: CssUnit.Percentage } percentage => FontWidths.FindKeyword((float)percentage.Number / FullPercentage),
            _ => null,
        };
    }

    private static void AddUnlessNormal(ImmutableArray<CssValue>.Builder values, CssValue value)
    {
        if (!IsKeyword(value, CssValueKeyword.Normal))
        {
            values.Add(value);
        }
    }

    // The word "none" switches all ligatures off, and only fits if everything else is normal.
    private static CssValue? BuildFontVariant(ImmutableArray<CssValue> parts)
    {
        var values = ImmutableArray.CreateBuilder<CssValue>();
        foreach (var part in parts)
        {
            AddUnlessNormal(values, part);
        }

        if (values.Count == 0)
        {
            return CssKeywordValue.Create(CssValueKeyword.Normal);
        }

        return values.Count > 1 && IsKeyword(values[0], CssValueKeyword.None)
            ? null
            : JoinWithSpaces(values.DrainToImmutable());
    }

    private CssListValue BuildFontSynthesis()
    {
        var values = ImmutableArray.CreateBuilder<CssValue>();
        Add(CssPropertyId.FontSynthesisWeight, CssValueKeyword.Weight);
        Add(CssPropertyId.FontSynthesisStyle, CssValueKeyword.Style);
        Add(CssPropertyId.FontSynthesisSmallCaps, CssValueKeyword.SmallCaps);
        if (values.Count == 0)
        {
            values.Add(CssKeywordValue.Create(CssValueKeyword.None));
        }

        return JoinWithSpaces(values.DrainToImmutable());

        void Add(CssPropertyId property, CssValueKeyword keyword)
        {
            if (IsKeyword(Read(property), CssValueKeyword.Auto))
            {
                values.Add(CssKeywordValue.Create(keyword));
            }
        }
    }

    private CssListValue BuildTextDecoration()
    {
        var values = ImmutableArray.CreateBuilder<CssValue>();
        Add(CssPropertyId.TextDecorationLine, CssValueKeyword.None);
        Add(CssPropertyId.TextDecorationThickness, CssValueKeyword.Auto);
        Add(CssPropertyId.TextDecorationStyle, CssValueKeyword.Solid);
        if (!IsKeyword(_values.GetOriginalValue(CssPropertyId.TextDecorationColor), CssValueKeyword.Currentcolor))
        {
            values.Add(Read(CssPropertyId.TextDecorationColor));
        }

        if (values.Count == 0)
        {
            values.Add(CssKeywordValue.Create(CssValueKeyword.None));
        }

        return JoinWithSpaces(values.DrainToImmutable());

        void Add(CssPropertyId property, CssValueKeyword initialKeyword)
        {
            var value = Read(property);
            if (!IsKeyword(value, initialKeyword))
            {
                values.Add(value);
            }
        }
    }

    private CssValue BuildTextWrap()
    {
        var mode = Read(CssPropertyId.TextWrapMode);
        var style = Read(CssPropertyId.TextWrapStyle);
        if (IsKeyword(style, CssValueKeyword.Auto))
        {
            return mode;
        }

        return IsKeyword(mode, CssValueKeyword.Wrap)
            ? style
            : JoinWithSpaces([mode, style]);
    }

    // The old property has words for the usual combinations.
    private CssValue BuildWhiteSpace()
    {
        var collapse = Read(CssPropertyId.WhiteSpaceCollapse);
        var mode = Read(CssPropertyId.TextWrapMode);
        var isWrapped = IsKeyword(mode, CssValueKeyword.Wrap);
        var keyword = (collapse as CssKeywordValue)?.Keyword switch
        {
            CssValueKeyword.Collapse when isWrapped => CssValueKeyword.Normal,
            CssValueKeyword.Collapse => CssValueKeyword.Nowrap,
            CssValueKeyword.Preserve when isWrapped => CssValueKeyword.PreWrap,
            CssValueKeyword.Preserve => CssValueKeyword.Pre,
            CssValueKeyword.PreserveBreaks when isWrapped => CssValueKeyword.PreLine,
            _ => (CssValueKeyword?)null,
        };
        if (keyword is { } usualKeyword)
        {
            return CssKeywordValue.Create(usualKeyword);
        }

        return isWrapped
            ? collapse
            : JoinWithSpaces([collapse, mode]);
    }

    private CssValue BuildTextBox()
    {
        var trim = Read(CssPropertyId.TextBoxTrim);
        var edge = Read(CssPropertyId.TextBoxEdge);
        if (IsKeyword(edge, CssValueKeyword.Auto))
        {
            return IsKeyword(trim, CssValueKeyword.None)
                ? CssKeywordValue.Create(CssValueKeyword.Normal)
                : trim;
        }

        // An edge alone means that both sides are trimmed.
        return IsKeyword(trim, CssValueKeyword.TrimBoth)
            ? edge
            : JoinWithSpaces([trim, edge]);
    }
}
