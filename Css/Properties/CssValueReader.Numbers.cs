// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css.Math;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Numbers and their units. A calculation is valid in all these places if its result has the right
// type.
internal sealed partial class CssValueReader
{
    private const double PercentagesPerNumber = 100;

    public CssValue? ReadInteger(CssNumberRange range = CssNumberRange.Integer, bool allowsPercentage = true)
    {
        ref readonly var token = ref _stream.Peek();
        if (token.Kind is CssTokenKind.Number)
        {
            return token.IsInteger && IsInRange(token.Number, range)
                ? CreateNumber(CssUnit.Integer)
                : null;
        }

        var options = allowsPercentage
            ? CssMathOptions.Percentage
            : CssMathOptions.None;
        return ReadCalculation(range, options, CssMathCategory.Number);
    }

    public CssValue? ReadNumber(CssNumberRange range)
    {
        ref readonly var token = ref _stream.Peek();
        if (token.Kind is CssTokenKind.Number)
        {
            return IsInRange(token.Number, range)
                ? CreateNumber(CssUnit.Number)
                : null;
        }

        return ReadCalculation(range, CssMathOptions.Percentage, CssMathCategory.Number);
    }

    public CssValue? ReadPercentage(CssNumberRange range)
    {
        ref readonly var token = ref _stream.Peek();
        if (token.Kind is CssTokenKind.Percentage)
        {
            return IsInRange(token.Number, range)
                ? CreateNumber(CssUnit.Percentage)
                : null;
        }

        return ReadCalculation(range, CssMathOptions.Percentage, CssMathCategory.Percentage);
    }

    // A plain percentage becomes a number: "50%" is the same as "0.5".
    public CssValue? ReadNumberOrPercentage(CssNumberRange range)
    {
        if (ReadNumber(range) is { } number)
        {
            return number;
        }

        var value = ReadPercentage(range);
        return value is CssNumericValue percentage
            ? CssNumericValue.Create(percentage.Number / PercentagesPerNumber, CssUnit.Number)
            : value;
    }

    // With the quirk, old pages can leave out the unit.
    public CssValue? ReadLength(CssNumberRange range, bool hasUnitlessQuirk = false)
    {
        ref readonly var token = ref _stream.Peek();
        if (token.Kind is CssTokenKind.Dimension)
        {
            var isValid = CssUnits.IsLength(token.Unit)
                && (token.Unit is not CssUnit.QuirkyEm || _mode is CssValueMode.BuiltIn)
                && IsInRange(token.Number, range);
            return isValid
                ? CreateNumber(token.Unit)
                : null;
        }

        if (token.Kind is CssTokenKind.Number)
        {
            if (!IsUnitlessLength(token.Number, hasUnitlessQuirk) || !IsInRange(token.Number, range))
            {
                return null;
            }

            var unit = _mode is CssValueMode.SvgAttribute
                ? CssUnit.UserUnit
                : CssUnit.Pixel;
            return CreateNumber(unit);
        }

        return _mode is CssValueMode.SvgAttribute
            ? null
            : ReadCalculation(range, CssMathOptions.None, CssMathCategory.Length);
    }

    public CssValue? ReadLengthOrPercentage(
        CssNumberRange range,
        bool hasUnitlessQuirk = false,
        CssMathOptions options = CssMathOptions.None)
    {
        var kind = _stream.Peek().Kind;
        if (kind is CssTokenKind.Dimension or CssTokenKind.Number)
        {
            return ReadLength(range, hasUnitlessQuirk);
        }

        if (kind is CssTokenKind.Percentage)
        {
            return ReadPercentage(range);
        }

        var categories = _mode is CssValueMode.SvgAttribute
            ? (ReadOnlySpan<CssMathCategory>)[CssMathCategory.Length, CssMathCategory.Percentage, CssMathCategory.LengthPercentage, CssMathCategory.Number]
            : [CssMathCategory.Length, CssMathCategory.Percentage, CssMathCategory.LengthPercentage];
        return ReadCalculation(range, options | CssMathOptions.Percentage, categories);
    }

    // In some old places, an angle of zero can lack the unit.
    public CssValue? ReadAngle(bool allowsUnitlessZero = false)
    {
        ref readonly var token = ref _stream.Peek();
        if (token.Kind is CssTokenKind.Dimension)
        {
            return CssUnits.GetCategory(token.Unit) is CssMathCategory.Angle
                ? CreateNumber(token.Unit)
                : null;
        }

        if (token.Kind is CssTokenKind.Number)
        {
            return allowsUnitlessZero && token.Number == 0
                ? CreateNumber(CssUnit.Degree)
                : null;
        }

        return ReadCalculation(CssNumberRange.All, CssMathOptions.None, CssMathCategory.Angle);
    }

    public CssValue? ReadTime(CssNumberRange range)
    {
        ref readonly var token = ref _stream.Peek();
        if (token.Kind is CssTokenKind.Dimension)
        {
            return CssUnits.GetCategory(token.Unit) is CssMathCategory.Time && IsInRange(token.Number, range)
                ? CreateNumber(token.Unit)
                : null;
        }

        return ReadCalculation(range, CssMathOptions.None, CssMathCategory.Time);
    }

    // A resolution is never negative.
    public CssValue? ReadResolution()
    {
        ref readonly var token = ref _stream.Peek();
        if (token.Kind is CssTokenKind.Dimension)
        {
            return CssUnits.GetCategory(token.Unit) is CssMathCategory.Resolution && token.Number >= 0
                ? CreateNumber(token.Unit)
                : null;
        }

        return ReadCalculation(CssNumberRange.NonNegative, CssMathOptions.None, CssMathCategory.Resolution);
    }

    // The words for a size that depends on the content.
    public static bool IsContentSize(CssValueKeyword keyword)
    {
        return keyword is
            CssValueKeyword.MinContent or
            CssValueKeyword.MaxContent or
            CssValueKeyword.FitContent or
            CssValueKeyword.Stretch or
            CssValueKeyword.WebkitMinContent or
            CssValueKeyword.WebkitMaxContent or
            CssValueKeyword.WebkitFitContent or
            CssValueKeyword.WebkitFillAvailable;
    }

    // Only a calculation can be outside of the range.
    private static bool IsInRange(double number, CssNumberRange range)
    {
        return range switch
        {
            CssNumberRange.All or CssNumberRange.Integer => true,
            CssNumberRange.NonNegative or CssNumberRange.NonNegativeInteger => number >= 0,
            CssNumberRange.PositiveInteger => number >= 1,
            _ => throw new ArgumentOutOfRangeException(nameof(range), range, "The range is not defined."),
        };
    }

    private bool IsUnitlessLength(double number, bool hasQuirk)
    {
        return number == 0
            || _mode is CssValueMode.SvgAttribute
            || (hasQuirk && _mode is CssValueMode.Quirks);
    }

    private CssNumericValue CreateNumber(CssUnit unit)
    {
        return CssNumericValue.Create(_stream.ReadAndSkipWhiteSpace().Number, unit);
    }

    private CssMathValue? ReadCalculation(CssNumberRange range, CssMathOptions options, params ReadOnlySpan<CssMathCategory> categories)
    {
        return ReadCalculation(range, options, null, categories);
    }

    private CssMathValue? ReadCalculation(
        CssNumberRange range,
        CssMathOptions options,
        CssColorChannels? channels,
        params ReadOnlySpan<CssMathCategory> categories)
    {
        if (_stream.Peek().Kind is not CssTokenKind.Function)
        {
            return null;
        }

        var start = _stream.Position;
        var parser = new CssMathParser(this, _stream, options, _context.Options.MaximumMathDepth, channels);
        if (parser.Read() is { } node && categories.Contains(node.Category))
        {
            _stream.SkipWhiteSpace();
            return new CssMathValue(node, range, options.HasFlag(CssMathOptions.FreeSpace));
        }

        _stream.Restore(start);
        return null;
    }
}
