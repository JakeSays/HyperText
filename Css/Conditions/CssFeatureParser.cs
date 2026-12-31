// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Conditions;

// Reads the test of a single feature. The name can be at the start, at the end or between two
// values, so this tries one form after the other. If the result is null, the stream can be
// anywhere.
internal sealed class CssFeatureParser
{
    private readonly CssTokenStream _stream;
    private readonly CssValueReader _values;

    public CssFeatureParser(CssTokenStream stream, CssParserContext context)
    {
        _stream = stream;
        _values = new CssValueReader(stream, context, CssValueMode.Standard);
    }

    public CssCondition? Read(CssFeatureScopes scope)
    {
        var start = _stream.Position;
        if (ReadNameFirst(scope) is { } test)
        {
            return test;
        }

        _stream.Restore(start);
        return ReadValueFirst(scope);
    }

    // The test of a custom property.
    public CssCondition? ReadStyle()
    {
        var start = _stream.Position;
        if (_stream.Peek().Kind is CssTokenKind.Identifier && CssIdentifierRules.IsCustomProperty(_stream.Peek().Text.Span))
        {
            var name = _stream.ReadAndSkipWhiteSpace().Text.ToString();
            if (_stream.IsAtEnd)
            {
                return new CssStyleTest(name, null);
            }

            if (_stream.Peek().Kind is CssTokenKind.Colon)
            {
                _stream.ReadAndSkipWhiteSpace();

                // The word "!important" is possible here, but does not have a meaning.
                if (_values.ReadCustomProperty(true, out _) is { } value)
                {
                    return new CssStyleTest(name, value);
                }
            }

            _stream.Restore(start);
        }

        return ReadStyleRange();
    }

    // Reads "width", "width: 100px" or "width < 100px".
    private CssFeatureTest? ReadNameFirst(CssFeatureScopes scope)
    {
        if (ReadName(scope, out var prefix) is not { } definition)
        {
            return null;
        }

        if (_stream.IsAtEnd)
        {
            return prefix is CssFeaturePrefix.None && !(scope is CssFeatureScopes.Media && definition.Kind is CssMediaFeatureKind.Fallback)
                ? new CssFeatureTest(definition, prefix, null)
                : null;
        }

        if (_stream.Peek().Kind is CssTokenKind.Colon)
        {
            _stream.ReadAndSkipWhiteSpace();
            return ReadValue(definition, scope) is { } value && _stream.IsAtEnd
                ? new CssFeatureTest(definition, prefix, value)
                : null;
        }

        if (prefix is not CssFeaturePrefix.None || !IsRange(definition, scope))
        {
            return null;
        }

        var rightOperator = ReadOperator();
        return rightOperator is not CssFeatureOperator.None && ReadValue(definition, scope) is { } rightValue && _stream.IsAtEnd
            ? new CssFeatureTest(definition, null, CssFeatureOperator.None, rightValue, rightOperator)
            : null;
    }

    // Reads "100px < width" or "100px < width < 200px". The kind of the first value depends on the
    // feature.
    private CssFeatureTest? ReadValueFirst(CssFeatureScopes scope)
    {
        var start = _stream.Position;
        SkipToOperator();
        if (_stream.IsAtEnd)
        {
            return null;
        }

        var operatorStart = _stream.NextStart;
        var leftOperator = ReadOperator();
        if (leftOperator is CssFeatureOperator.None
            || ReadName(scope, out var prefix) is not { } definition
            || prefix is not CssFeaturePrefix.None
            || !IsRange(definition, scope))
        {
            return null;
        }

        var nameEnd = _stream.Position;
        _stream.Restore(start);
        if (ReadValue(definition, scope) is not { } leftValue || _stream.NextStart != operatorStart)
        {
            return null;
        }

        _stream.Restore(nameEnd);
        if (_stream.IsAtEnd)
        {
            return new CssFeatureTest(definition, leftValue, leftOperator, null, CssFeatureOperator.None);
        }

        var rightOperator = ReadOperator();
        var hasSameDirection = (IsLess(leftOperator) && IsLess(rightOperator)) || (IsGreater(leftOperator) && IsGreater(rightOperator));
        return hasSameDirection && ReadValue(definition, scope) is { } rightValue
            ? new CssFeatureTest(definition, leftValue, leftOperator, rightValue, rightOperator)
            : null;
    }

    private CssStyleRangeTest? ReadStyleRange()
    {
        if (ReadUnparsed() is not { } first)
        {
            return null;
        }

        var firstOperator = ReadOperator();
        if (firstOperator is CssFeatureOperator.None || ReadUnparsed() is not { } second)
        {
            return null;
        }

        if (_stream.IsAtEnd)
        {
            return new CssStyleRangeTest(first, firstOperator, second);
        }

        // Chromium only compares the numbers of the operators, so "=" and "<" also fit together.
        var secondOperator = ReadOperator();
        var areCompatible = secondOperator is not CssFeatureOperator.None && int.Abs(secondOperator - firstOperator) <= 1;
        return areCompatible && ReadUnparsed() is { } third && _stream.IsAtEnd
            ? new CssStyleRangeTest(first, firstOperator, second, secondOperator, third)
            : null;
    }

    // Reads everything up to the next operator as text.
    private CssUnparsedValue? ReadUnparsed()
    {
        var start = _stream.Position;
        while (!_stream.IsAtEnd)
        {
            _stream.SkipUntil(CssTokenKind.Delimiter);
            if (_stream.IsAtEnd || IsOperator(_stream.Peek()))
            {
                break;
            }

            _stream.Read();
        }

        var text = _stream.GetText(start, _stream.Position - start).ToString();
        return text.Length == 0
            ? null
            : _values.ReadUnparsedText(text);
    }

    private CssMediaFeatureDefinition? ReadName(CssFeatureScopes scope, out CssFeaturePrefix prefix)
    {
        prefix = CssFeaturePrefix.None;
        if (_stream.Peek().Kind is not CssTokenKind.Identifier)
        {
            return null;
        }

        var definition = CssMediaFeatures.Find(_stream.Peek().Text.Span, scope, out prefix);
        if (definition is not null)
        {
            _stream.ReadAndSkipWhiteSpace();
        }

        return definition;
    }

    private CssFeatureOperator ReadOperator()
    {
        if (!IsOperator(_stream.Peek()))
        {
            return CssFeatureOperator.None;
        }

        var first = _stream.Read().Delimiter;
        var hasEqualSign = first is not '=' && _stream.Peek().IsDelimiter('=');
        if (hasEqualSign)
        {
            _stream.Read();
        }

        _stream.SkipWhiteSpace();
        return first switch
        {
            '=' => CssFeatureOperator.Equal,
            '<' => hasEqualSign
                ? CssFeatureOperator.LessOrEqual
                : CssFeatureOperator.Less,
            _ => hasEqualSign
                ? CssFeatureOperator.GreaterOrEqual
                : CssFeatureOperator.Greater,
        };
    }

    private void SkipToOperator()
    {
        while (!_stream.IsAtEnd)
        {
            _stream.SkipUntil(CssTokenKind.Delimiter, CssTokenKind.Colon);
            if (_stream.IsAtEnd || _stream.Peek().Kind is CssTokenKind.Colon || IsOperator(_stream.Peek()))
            {
                return;
            }

            _stream.Read();
        }
    }

    private static bool IsOperator(in CssToken token)
    {
        return token.Kind is CssTokenKind.Delimiter && token.Delimiter is '<' or '>' or '=';
    }

    private static bool IsLess(CssFeatureOperator featureOperator)
    {
        return featureOperator is CssFeatureOperator.Less or CssFeatureOperator.LessOrEqual;
    }

    private static bool IsGreater(CssFeatureOperator featureOperator)
    {
        return featureOperator is CssFeatureOperator.Greater or CssFeatureOperator.GreaterOrEqual;
    }

    // Chromium also compares the orientation of a container with an operator.
    private static bool IsRange(CssMediaFeatureDefinition definition, CssFeatureScopes scope)
    {
        return definition.Kind switch
        {
            CssMediaFeatureKind.Length => true,
            CssMediaFeatureKind.Integer => true,
            CssMediaFeatureKind.Ratio => true,
            CssMediaFeatureKind.Resolution => true,
            CssMediaFeatureKind.Number => definition.Feature is CssMediaFeature.DevicePixelRatio,
            CssMediaFeatureKind.Keyword => scope is CssFeatureScopes.Size,
            CssMediaFeatureKind.Flag => false,
            CssMediaFeatureKind.Fallback => false,
            _ => throw new ArgumentOutOfRangeException(nameof(definition), definition.Kind, "The kind is not defined."),
        };
    }

    private CssValue? ReadValue(CssMediaFeatureDefinition definition, CssFeatureScopes scope)
    {
        var value = definition.Kind switch
        {
            CssMediaFeatureKind.Keyword => _values.ReadKeyword(definition.Keywords.AsSpan()),
            CssMediaFeatureKind.Length => ReadZero() ?? _values.ReadLength(CssNumberRange.All),
            CssMediaFeatureKind.Integer => _values.ReadInteger(),
            CssMediaFeatureKind.Number => _values.ReadNumber(CssNumberRange.All),
            CssMediaFeatureKind.Ratio => ReadRatio(),
            CssMediaFeatureKind.Resolution => _values.ReadResolution(),
            CssMediaFeatureKind.Flag => ReadFlag(),
            CssMediaFeatureKind.Fallback => _values.ReadPositionFallback(),
            _ => throw new ArgumentOutOfRangeException(nameof(definition), definition.Kind, "The kind is not defined."),
        };

        // A condition outside of a container does not have an element.
        return value is CssMathValue { Node: var node } && (node.HasRandom || (scope is CssFeatureScopes.Media && node.DependsOnElement))
            ? null
            : value;
    }

    // A length of zero can lack the unit. Unlike everywhere else, this also applies to a
    // calculation.
    private CssValue? ReadZero()
    {
        var start = _stream.Position;
        if (_values.ReadNumber(CssNumberRange.All) is { } number && FindNumber(number) == 0)
        {
            return number;
        }

        _stream.Restore(start);
        return null;
    }

    private CssValue? ReadFlag()
    {
        return _values.ReadNumber(CssNumberRange.All) is { } number && FindNumber(number) is null or 0 or 1
            ? number
            : null;
    }

    private CssRatioValue? ReadRatio()
    {
        // In Chromium, a length is also valid.
        var width = _values.ReadNumber(CssNumberRange.All) ?? _values.ReadLength(CssNumberRange.All) ?? _values.ReadResolution();
        if (width is null || FindNumber(width) < 0)
        {
            return null;
        }

        if (!_values.SkipSlash())
        {
            return new CssRatioValue(width, CssNumericValue.Create(1, CssUnit.Integer));
        }

        if (_values.ReadNumber(CssNumberRange.NonNegative) is not { } height)
        {
            return null;
        }

        // "0/0" counts as an infinite ratio.
        return FindNumber(width) == 0 && FindNumber(height) == 0
            ? new CssRatioValue(CssNumericValue.Create(1, CssUnit.Integer), CssNumericValue.Create(0, CssUnit.Integer))
            : new CssRatioValue(width, height);
    }

    private static double? FindNumber(CssValue value)
    {
        return value switch
        {
            CssNumericValue number => number.Number * CssUnits.GetCanonicalFactor(number.Unit),
            CssMathValue calculation => calculation.FindKnownNumber(),
            _ => null,
        };
    }
}
