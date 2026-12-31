// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Globalization;
using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Layout.Forms;

// Finds how many characters a field for numbers needs, if the document defines the smallest and the
// largest number.
internal static class NumberFieldSize
{
    private const string AnyStep = "any";
    private const string UsualStep = "1";

    // Returns null if the numbers do not have limits.
    public static int? Find(InputElement input)
    {
        var step = input.GetAttribute(HtmlAttribute.Step);
        if (string.Equals(step, AnyStep, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!IsNumber(input.GetAttribute(HtmlAttribute.Min)) || !IsNumber(input.GetAttribute(HtmlAttribute.Max)))
        {
            return null;
        }

        var minimum = Measure(input.Minimum);
        var maximum = Measure(input.Maximum);
        var validStep = IsNumber(step)
            ? step!
            : UsualStep;
        var size = Measure(validStep);
        var digitCount = int.Max(int.Max(minimum.Before, maximum.Before), size.Before);
        var fractionCount = int.Max(int.Max(minimum.After, maximum.After), size.After);
        return fractionCount > 0
            ? digitCount + fractionCount + 1
            : digitCount;
    }

    private static bool IsNumber(string? text)
    {
        return text is not null && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number);
    }

    // Counts the characters before the exponent. A number with a positive exponent only counts its
    // digits, as in Chromium.
    private static NumberLength Measure(string text)
    {
        var parts = text.Split('e', 'E');
        var exponent = parts.Length > 1
            ? int.Parse(parts[1], CultureInfo.InvariantCulture)
            : 0;
        var signLength = parts[0].StartsWith('-')
            ? 1
            : 0;
        var number = parts[0].TrimStart('-', '+');
        var point = number.IndexOf('.', StringComparison.Ordinal);
        if (point >= 0)
        {
            exponent -= number.Length - point - 1;
        }

        var digits = number.Replace(".", "", StringComparison.Ordinal).TrimStart('0');
        var digitCount = int.Max(digits.Length, 1);
        if (exponent >= 0)
        {
            return new NumberLength(signLength + digitCount, 0);
        }

        var beforeCount = digitCount + exponent;
        return beforeCount > 0
            ? new NumberLength(signLength + beforeCount, digitCount - beforeCount)
            : new NumberLength(signLength + 1, digitCount - beforeCount);
    }

    private readonly struct NumberLength
    {
        // The number of characters before the decimal point
        public int Before { get; }

        public int After { get; }

        public NumberLength(int before, int after)
        {
            Before = before;
            After = after;
        }
    }
}
