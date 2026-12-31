// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Rules;

// Reads the parts of rules such as "@font-face". They look like declarations, but are neither
// important nor replaced by an inherited value.
internal sealed class CssDescriptorParser
{
    private const int MaximumNameLength = 23;
    private const int MaximumCodePoint = 0x10FFFF;

    private readonly CssTokenStream _stream;
    private readonly CssValueReader _fontValues;
    private readonly CssValueReader _values;

    public CssDescriptorParser(CssTokenStream stream, CssParserContext context)
    {
        _stream = stream;
        _fontValues = new CssValueReader(stream, context, CssValueMode.FontFace);
        _values = new CssValueReader(stream, context, CssValueMode.Descriptor);
    }

    // The next token is the name. If the result is false, the stream can be anywhere in the
    // declaration.
    public bool Read(CssRuleKind rule, List<CssDescriptorValue> output)
    {
        var name = _stream.ReadAndSkipWhiteSpace().Text;
        if (_stream.Peek().Kind is not CssTokenKind.Colon)
        {
            return false;
        }

        _stream.ReadAndSkipWhiteSpace();
        if (FindDescriptor(name.Span) is not { } descriptor || ReadValue(rule, descriptor) is not { } value || !_stream.IsAtEnd)
        {
            return false;
        }

        var customName = descriptor is CssDescriptor.Custom
            ? name.ToString()
            : null;
        output.Add(new CssDescriptorValue(descriptor, value, customName));
        return true;
    }

    private static CssDescriptor? FindDescriptor(ReadOnlySpan<char> name)
    {
        if (CssIdentifierRules.IsCustomProperty(name))
        {
            return CssDescriptor.Custom;
        }

        if (name.Length > MaximumNameLength)
        {
            return null;
        }

        Span<char> lowercaseName = stackalloc char[MaximumNameLength];
        CssCharacters.ToLowercase(name, lowercaseName);
        return lowercaseName[..name.Length] switch
        {
            "additive-symbols" => CssDescriptor.AdditiveSymbols,
            "ascent-override" => CssDescriptor.AscentOverride,
            "base-palette" => CssDescriptor.BasePalette,
            "descent-override" => CssDescriptor.DescentOverride,
            "fallback" => CssDescriptor.Fallback,
            "font-display" => CssDescriptor.FontDisplay,
            "font-family" => CssDescriptor.FontFamily,
            "font-feature-settings" => CssDescriptor.FontFeatureSettings,
            "font-stretch" => CssDescriptor.FontStretch,
            "font-style" => CssDescriptor.FontStyle,
            "font-variant" => CssDescriptor.FontVariant,
            "font-variation-settings" => CssDescriptor.FontVariationSettings,
            "font-weight" => CssDescriptor.FontWeight,
            "inherits" => CssDescriptor.Inherits,
            "initial-value" => CssDescriptor.InitialValue,
            "line-gap-override" => CssDescriptor.LineGapOverride,
            "navigation" => CssDescriptor.Navigation,
            "negative" => CssDescriptor.Negative,
            "override-colors" => CssDescriptor.OverrideColors,
            "pad" => CssDescriptor.Pad,
            "prefix" => CssDescriptor.Prefix,
            "range" => CssDescriptor.Range,
            "result" => CssDescriptor.Result,
            "size-adjust" => CssDescriptor.SizeAdjust,
            "speak-as" => CssDescriptor.SpeakAs,
            "src" => CssDescriptor.Src,
            "suffix" => CssDescriptor.Suffix,
            "symbols" => CssDescriptor.Symbols,
            "syntax" => CssDescriptor.Syntax,
            "system" => CssDescriptor.System,
            "types" => CssDescriptor.Types,
            "unicode-range" => CssDescriptor.UnicodeRange,
            _ => null,
        };
    }

    private CssValue? ReadValue(CssRuleKind rule, CssDescriptor descriptor)
    {
        return rule switch
        {
            CssRuleKind.FontFace => ReadFontFace(descriptor),
            CssRuleKind.FontPaletteValues => ReadFontPalette(descriptor),
            CssRuleKind.CounterStyle => ReadCounterStyle(descriptor),
            CssRuleKind.Property => ReadProperty(descriptor),
            CssRuleKind.ViewTransition => ReadViewTransition(descriptor),
            CssRuleKind.Function => descriptor is CssDescriptor.Custom or CssDescriptor.Result
                ? _values.ReadUnparsed(CssUnparsedOptions.None, out _)
                : null,
            _ => throw new ArgumentOutOfRangeException(nameof(rule), rule, "The rule does not have descriptors."),
        };
    }

    // A descriptor of another rule does not have a value here. The same is true for the other
    // methods.
    private CssValue? ReadFontFace(CssDescriptor descriptor)
    {
        switch (descriptor)
        {
            case CssDescriptor.FontFamily:
                return _fontValues.PeekKeyword() is { } keyword && CssValueReader.IsGenericFont(keyword)
                    ? null
                    : _fontValues.ReadFontFamilyName();
            case CssDescriptor.Src:
                return ReadFontSources();
            case CssDescriptor.UnicodeRange:
                using (_stream.AllowUnicodeRanges(true))
                {
                    return ReadUnicodeRanges();
                }

            case CssDescriptor.FontDisplay:
                return _fontValues.ReadKeyword(
                    CssValueKeyword.Auto,
                    CssValueKeyword.Block,
                    CssValueKeyword.Swap,
                    CssValueKeyword.Fallback,
                    CssValueKeyword.Optional);
            case CssDescriptor.FontStretch:
                return _fontValues.ReadFontStretch();
            case CssDescriptor.FontStyle:
                return _fontValues.ReadFontStyle();
            case CssDescriptor.FontWeight:
                return _fontValues.ReadFontWeight();
            case CssDescriptor.FontVariant:
                return ReadFontVariants();
            case CssDescriptor.FontFeatureSettings:
                return _fontValues.ReadFontFeatureSettings();
            case CssDescriptor.FontVariationSettings:
                return _fontValues.ReadFontFaceVariationSettings();
            case CssDescriptor.AscentOverride:
            case CssDescriptor.DescentOverride:
            case CssDescriptor.LineGapOverride:
                return (CssValue?)_fontValues.ReadKeyword(CssValueKeyword.Normal) ?? _fontValues.ReadPercentage(CssNumberRange.NonNegative);
            case CssDescriptor.SizeAdjust:
                return _fontValues.ReadPercentage(CssNumberRange.NonNegative);
            default:
                return null;
        }
    }

    // An entry with an error only disables itself, so that old browsers can have an entry of their
    // own.
    private CssListValue? ReadFontSources()
    {
        var sources = ImmutableArray.CreateBuilder<CssValue>();
        do
        {
            var source = _fontValues.PeekFunction() is CssValueKeyword.Local
                ? ReadLocalFont()
                : ReadFontUrl();
            _stream.SkipWhiteSpace();
            if (source is not null && (_stream.IsAtEnd || _stream.Peek().Kind is CssTokenKind.Comma))
            {
                sources.Add(source);
            }
            else
            {
                _stream.SkipUntil(CssTokenKind.Comma);
            }
        }
        while (!_stream.IsAtEnd && _fontValues.SkipComma());

        return CreateList(CssListSeparator.Comma, sources);
    }

    private CssFontSourceValue? ReadLocalFont()
    {
        using var block = _stream.EnterBlock();
        _stream.SkipWhiteSpace();
        var name = _fontValues.ReadString()?.Text ?? _fontValues.ReadUnquotedFontName();
        return name is not null && _stream.IsAtEnd
            ? new CssFontSourceValue(name)
            : null;
    }

    private CssFontSourceValue? ReadFontUrl()
    {
        if (_fontValues.ReadUrl() is not { } url)
        {
            return null;
        }

        var format = "";
        if (_fontValues.PeekFunction() is CssValueKeyword.Format)
        {
            using (_stream.EnterBlock())
            {
                _stream.SkipWhiteSpace();
                var text = _fontValues.ReadString()?.Text ?? ReadFontFormat();
                if (text is null || !IsSupportedFormat(text) || !_stream.IsAtEnd)
                {
                    return null;
                }

                format = text;
            }

            _stream.SkipWhiteSpace();
        }

        var technologies = ImmutableArray<CssValueKeyword>.Empty;
        if (_fontValues.PeekFunction() is CssValueKeyword.Tech)
        {
            technologies = ReadFontTechnologies();
            if (technologies.IsEmpty)
            {
                return null;
            }

            _stream.SkipWhiteSpace();
        }

        return new CssFontSourceValue(url, format, technologies);
    }

    private string? ReadFontFormat()
    {
        var keyword = _fontValues.ReadKeyword(
            CssValueKeyword.Collection,
            CssValueKeyword.Opentype,
            CssValueKeyword.Truetype,
            CssValueKeyword.Woff,
            CssValueKeyword.Woff2);
        return keyword?.ToString();
    }

    private static bool IsSupportedFormat(string text)
    {
        return CssCharacters.ToLowercase(text) is
            "collection" or
            "opentype" or
            "truetype" or
            "woff" or
            "woff2" or
            "opentype-variations" or
            "truetype-variations" or
            "woff-variations" or
            "woff2-variations";
    }

    // The result is empty if there is an error, or if browsers do not support one of the
    // technologies.
    private ImmutableArray<CssValueKeyword> ReadFontTechnologies()
    {
        using var block = _stream.EnterBlock();
        _stream.SkipWhiteSpace();
        var technologies = ImmutableArray.CreateBuilder<CssValueKeyword>();
        do
        {
            var technology = _fontValues.ReadKeyword(
                CssValueKeyword.FeaturesOpentype,
                CssValueKeyword.FeaturesAat,
                CssValueKeyword.ColorColrv0,
                CssValueKeyword.ColorColrv1,
                CssValueKeyword.ColorSbix,
                CssValueKeyword.ColorCbdt,
                CssValueKeyword.Variations,
                CssValueKeyword.Palettes);
            if (technology is null)
            {
                return [];
            }

            if (!technologies.Contains(technology.Keyword))
            {
                technologies.Add(technology.Keyword);
            }
        }
        while (_fontValues.SkipComma());

        return _stream.IsAtEnd
            ? technologies.DrainToImmutable()
            : [];
    }

    private CssListValue? ReadUnicodeRanges()
    {
        var ranges = ImmutableArray.CreateBuilder<CssValue>();
        do
        {
            if (_stream.Peek().Kind is not CssTokenKind.UnicodeRange)
            {
                return null;
            }

            var token = _stream.ReadAndSkipWhiteSpace();
            if (token.FirstCodePoint > token.LastCodePoint || token.LastCodePoint > MaximumCodePoint)
            {
                return null;
            }

            ranges.Add(new CssUnicodeRangeValue(token.FirstCodePoint, token.LastCodePoint));
        }
        while (_fontValues.SkipComma());

        return CreateList(CssListSeparator.Comma, ranges);
    }

    // The word "all" must be alone. Chromium ignores an empty entry.
    private CssValue? ReadFontVariants()
    {
        var variants = ImmutableArray.CreateBuilder<CssValue>();
        do
        {
            if (_fontValues.ReadKeyword(CssValueKeyword.All) is { } all)
            {
                return variants.Count == 0
                    ? all
                    : null;
            }

            if (_fontValues.ReadKeyword(CssValueKeyword.Normal, CssValueKeyword.SmallCaps) is { } variant)
            {
                variants.Add(variant);
            }
        }
        while (_fontValues.SkipComma());

        return CreateList(CssListSeparator.Comma, variants);
    }

    private CssValue? ReadFontPalette(CssDescriptor descriptor)
    {
        return descriptor switch
        {
            CssDescriptor.FontFamily => _values.ReadFontFamilies(false),
            CssDescriptor.BasePalette => (CssValue?)_values.ReadKeyword(CssValueKeyword.Light, CssValueKeyword.Dark)
                ?? _values.ReadInteger(CssNumberRange.NonNegativeInteger),
            CssDescriptor.OverrideColors => ReadColorOverrides(),
            _ => null,
        };
    }

    // Pairs of a number in the palette and its new color. The color must not depend on an element.
    private CssListValue? ReadColorOverrides()
    {
        var overrides = ImmutableArray.CreateBuilder<CssValue>();
        do
        {
            if (_values.ReadInteger(CssNumberRange.NonNegativeInteger) is not { } index || _values.ReadAbsoluteColor() is not { } color)
            {
                return null;
            }

            overrides.Add(new CssPairValue(index, color, true));
        }
        while (_values.SkipComma());

        return CreateList(CssListSeparator.Comma, overrides);
    }

    private CssValue? ReadCounterStyle(CssDescriptor descriptor)
    {
        return descriptor switch
        {
            CssDescriptor.System => ReadCounterSystem(),
            CssDescriptor.Negative => ReadCounterNegative(),
            CssDescriptor.Prefix or CssDescriptor.Suffix => ReadCounterSymbol(),
            CssDescriptor.Range => ReadCounterRanges(),
            CssDescriptor.Pad => ReadWeightedSymbol(),
            CssDescriptor.Fallback => _values.ReadCounterStyleName(),
            CssDescriptor.Symbols => ReadCounterSymbols(),
            CssDescriptor.AdditiveSymbols => ReadAdditiveSymbols(),
            CssDescriptor.SpeakAs => (CssValue?)_values.ReadKeyword(
                CssValueKeyword.Auto,
                CssValueKeyword.Bullets,
                CssValueKeyword.Numbers,
                CssValueKeyword.Words) ?? _values.ReadCounterStyleName(),
            _ => null,
        };
    }

    private CssValue? ReadCounterSystem()
    {
        var system = _values.ReadKeyword(
            CssValueKeyword.Cyclic,
            CssValueKeyword.Symbolic,
            CssValueKeyword.Alphabetic,
            CssValueKeyword.Numeric,
            CssValueKeyword.Additive);
        if (system is not null)
        {
            return system;
        }

        if (_values.ReadKeyword(CssValueKeyword.Fixed) is { } fixedSystem)
        {
            var first = _values.ReadInteger() ?? CssNumericValue.Create(1, CssUnit.Integer);
            return new CssPairValue(fixedSystem, first, true);
        }

        return _values.ReadKeyword(CssValueKeyword.Extends) is { } extends && _values.ReadCounterStyleName() is { } name
            ? new CssPairValue(extends, name, true)
            : null;
    }

    private CssValue? ReadCounterSymbol()
    {
        return (CssValue?)_values.ReadString() ?? _values.ReadIdentifier();
    }

    private CssValue? ReadCounterNegative()
    {
        var before = ReadCounterSymbol();
        if (before is null || _stream.IsAtEnd)
        {
            return before;
        }

        return ReadCounterSymbol() is { } after
            ? new CssPairValue(before, after, true)
            : null;
    }

    private CssValue? ReadCounterRanges()
    {
        if (_values.ReadKeyword(CssValueKeyword.Auto) is { } automatic)
        {
            return automatic;
        }

        var ranges = ImmutableArray.CreateBuilder<CssValue>();
        do
        {
            if (ReadCounterBound() is not { } lower || ReadCounterBound() is not { } upper || GetNumber(lower) > GetNumber(upper))
            {
                return null;
            }

            ranges.Add(new CssPairValue(lower, upper, true));
        }
        while (_values.SkipComma());

        return CreateList(CssListSeparator.Comma, ranges);
    }

    private CssValue? ReadCounterBound()
    {
        return (CssValue?)_values.ReadKeyword(CssValueKeyword.Infinite) ?? _values.ReadInteger();
    }

    // A number and a symbol in any order.
    private CssPairValue? ReadWeightedSymbol()
    {
        var number = _values.ReadInteger(CssNumberRange.NonNegativeInteger);
        var symbol = ReadCounterSymbol();
        number ??= _values.ReadInteger(CssNumberRange.NonNegativeInteger);
        return number is null || symbol is null
            ? null
            : new CssPairValue(number, symbol, true);
    }

    private CssListValue? ReadCounterSymbols()
    {
        var symbols = ImmutableArray.CreateBuilder<CssValue>();
        while (!_stream.IsAtEnd)
        {
            if (ReadCounterSymbol() is not { } symbol)
            {
                return null;
            }

            symbols.Add(symbol);
        }

        return CreateList(CssListSeparator.Space, symbols);
    }

    // The numbers have to become smaller.
    private CssListValue? ReadAdditiveSymbols()
    {
        var symbols = ImmutableArray.CreateBuilder<CssValue>();
        double? lastNumber = null;
        do
        {
            if (ReadWeightedSymbol() is not { } symbol)
            {
                return null;
            }

            var number = GetNumber(symbol.First);
            if (number >= lastNumber)
            {
                return null;
            }

            lastNumber = number;
            symbols.Add(symbol);
        }
        while (_values.SkipComma());

        return CreateList(CssListSeparator.Comma, symbols);
    }

    // The result is null for the word "infinite".
    private static double? GetNumber(CssValue value)
    {
        return value switch
        {
            CssNumericValue number => number.Number,
            CssMathValue calculation => calculation.FindKnownNumber(),
            _ => null,
        };
    }

    private CssValue? ReadProperty(CssDescriptor descriptor)
    {
        return descriptor switch
        {
            CssDescriptor.Syntax => _values.ReadString() is { } syntax && CssSyntax.Parse(syntax.Text) is not null
                ? syntax
                : null,
            CssDescriptor.Inherits => _values.ReadKeyword(CssValueKeyword.True, CssValueKeyword.False),
            CssDescriptor.InitialValue => _values.ReadUnparsed(CssUnparsedOptions.None, out _),
            _ => null,
        };
    }

    private CssValue? ReadViewTransition(CssDescriptor descriptor)
    {
        return descriptor switch
        {
            CssDescriptor.Navigation => _values.ReadKeyword(CssValueKeyword.Auto, CssValueKeyword.None),
            CssDescriptor.Types => (CssValue?)_values.ReadKeyword(CssValueKeyword.None) ?? ReadTransitionTypes(),
            _ => null,
        };
    }

    private CssListValue? ReadTransitionTypes()
    {
        var types = ImmutableArray.CreateBuilder<CssValue>();
        while (!_stream.IsAtEnd)
        {
            if (_values.PeekKeyword() is CssValueKeyword.None
                || _values.ReadIdentifier() is not { } type
                || type.Name.StartsWith("-ua-", StringComparison.Ordinal))
            {
                return null;
            }

            types.Add(type);
        }

        return CreateList(CssListSeparator.Space, types);
    }

    private static CssListValue? CreateList(CssListSeparator separator, ImmutableArray<CssValue>.Builder values)
    {
        return values.Count == 0
            ? null
            : new CssListValue(separator, values.DrainToImmutable());
    }
}
