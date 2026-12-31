// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The speed of an animation between its start and its end.
internal sealed partial class CssValueReader
{
    private CssValue? ReadTimingFunction()
    {
        return PeekFunction() switch
        {
            CssValueKeyword.Linear => ReadFunction(ReadLinearPoints),
            CssValueKeyword.Steps => ReadFunction(ReadSteps),
            CssValueKeyword.CubicBezier => ReadFunction(ReadCurvePoints),
            _ => ReadKeyword(
                CssValueKeyword.Ease,
                CssValueKeyword.Linear,
                CssValueKeyword.EaseIn,
                CssValueKeyword.EaseOut,
                CssValueKeyword.EaseInOut,
                CssValueKeyword.StepStart,
                CssValueKeyword.StepEnd),
        };
    }

    // Reads the two points between the start and the end of the curve. Only the horizontal places
    // are limited.
    private CssFunctionValue? ReadCurvePoints()
    {
        const int CoordinateCount = 4;
        var coordinates = ImmutableArray.CreateBuilder<CssValue>(CoordinateCount);
        do
        {
            var isHorizontal = coordinates.Count % 2 == 0;
            if (FindKnownNumber(ReadNumber(CssNumberRange.All)) is not { } number || (isHorizontal && number is < 0 or > 1))
            {
                return null;
            }

            coordinates.Add(CssNumericValue.Create(number, CssUnit.Number));
        }
        while (coordinates.Count < CoordinateCount && SkipComma());

        return coordinates.Count == CoordinateCount
            ? new CssFunctionValue(CssValueKeyword.CubicBezier, coordinates.DrainToImmutable())
            : null;
    }

    // Reads "steps(3, jump-start)". The text does not contain the usual word.
    private CssFunctionValue? ReadSteps()
    {
        if (ReadPositiveInteger() is not { } count)
        {
            return null;
        }

        CssKeywordValue? position = null;
        if (SkipComma())
        {
            position = ReadKeyword(
                CssValueKeyword.Start,
                CssValueKeyword.End,
                CssValueKeyword.JumpBoth,
                CssValueKeyword.JumpEnd,
                CssValueKeyword.JumpNone,
                CssValueKeyword.JumpStart);
            if (position is null)
            {
                return null;
            }
        }

        // A single step needs a jump at one of the ends to change anything.
        if (position is { Keyword: CssValueKeyword.JumpNone } && FindKnownNumber(count) < 2)
        {
            return null;
        }

        return position is null or { Keyword: CssValueKeyword.End or CssValueKeyword.JumpEnd }
            ? new CssFunctionValue(CssValueKeyword.Steps, [count])
            : new CssFunctionValue(CssValueKeyword.Steps, [count, position]);
    }

    // Reads "linear(0, 0.5 20% 40%, 1)". A point consists of its height and up to two places in the
    // time. All places are filled in, and none of them is before an earlier one.
    private CssFunctionValue? ReadLinearPoints()
    {
        var heights = new List<double>();
        var places = new List<double?>();
        var stopCount = 0;
        var largestPlace = double.NegativeInfinity;
        do
        {
            if (!ReadLinearStop(out var height, out var start, out var end))
            {
                return null;
            }

            if (start is null && stopCount == 0)
            {
                start = 0;
            }

            AddPoint(height, start);
            if (end is not null)
            {
                AddPoint(height, end);
            }

            stopCount++;
        }
        while (SkipComma());

        if (stopCount < 2 || !_stream.IsAtEnd)
        {
            return null;
        }

        places[^1] ??= double.Max(FullPercentage, largestPlace);
        FillPlaces(places);
        var points = ImmutableArray.CreateBuilder<CssValue>(places.Count);
        for (var i = 0; i < places.Count; i++)
        {
            points.Add(new CssPairValue(
                CssNumericValue.Create(heights[i], CssUnit.Number),
                CssNumericValue.Create(places[i].GetValueOrDefault(), CssUnit.Percentage),
                true));
        }

        return new CssFunctionValue(CssValueKeyword.Linear, points.MoveToImmutable());

        void AddPoint(double height, double? place)
        {
            if (place is not null)
            {
                largestPlace = double.Max(largestPlace, place.Value);
                place = largestPlace;
            }

            heights.Add(height);
            places.Add(place);
        }
    }

    // The number and the percentages can be in any order. All of them have to be known, because the
    // places are compared.
    private bool ReadLinearStop(out double height, out double? start, out double? end)
    {
        double? foundHeight = null;
        start = null;
        end = null;
        while (!_stream.IsAtEnd && _stream.Peek().Kind is not CssTokenKind.Comma)
        {
            var number = ReadNumber(CssNumberRange.All);
            if (foundHeight is null && number is not null)
            {
                foundHeight = FindKnownNumber(number);
                if (foundHeight is not null)
                {
                    continue;
                }

                break;
            }

            var hadStart = start is not null;
            start ??= FindKnownNumber(ReadPercentage(CssNumberRange.All));
            if (hadStart || start is null)
            {
                foundHeight = null;
                break;
            }

            if (ReadPercentage(CssNumberRange.All) is { } second)
            {
                end = FindKnownNumber(second);
                if (end is null)
                {
                    foundHeight = null;
                    break;
                }
            }
        }

        height = foundHeight.GetValueOrDefault();
        return foundHeight is not null;
    }

    // Spreads the points that lack a place evenly between their neighbors.
    private static void FillPlaces(List<double?> places)
    {
        for (var i = 1; i < places.Count; i++)
        {
            if (places[i] is not null)
            {
                continue;
            }

            var next = places.FindIndex(i, static place => place is not null);
            var previousPlace = places[i - 1].GetValueOrDefault();
            places[i] = previousPlace + ((places[next].GetValueOrDefault() - previousPlace) / (next - i + 1));
        }
    }

    // The number of a value, unless it is a calculation that depends on the element.
    private static double? FindKnownNumber(CssValue? value)
    {
        return value switch
        {
            CssNumericValue number => number.Number,
            CssMathValue calculation => calculation.FindKnownNumber(),
            _ => null,
        };
    }
}
