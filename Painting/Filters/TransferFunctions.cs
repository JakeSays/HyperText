// Copyright (C) 2004, 2005, 2006, 2007 Nikolas Zimmermann <zimmermann@kde.org>
// Copyright (C) 2004, 2005 Rob Buis <buis@kde.org>
// Copyright (C) 2005 Eric Seidel <eric@webkit.org>
// Copyright (C) 2013 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Dom.Svg;

namespace HyperText.Painting.Filters;

// Creates the tables for the element "feComponentTransfer".
internal static class TransferFunctions
{
    private const int ValueCount = 256;

    // The table replaces each value of a channel. If the element is missing, the values stay as
    // they are.
    public static ImmutableArray<byte> CreateTable(SvgTransferFunctionElement? element)
    {
        var table = ImmutableArray.CreateBuilder<byte>(ValueCount);
        for (var i = 0; i < ValueCount; i++)
        {
            var input = (double)i / byte.MaxValue;
            var output = element is null
                ? input
                : Calculate(element, input);
            table.Add((byte)Math.Clamp(output * byte.MaxValue, 0, byte.MaxValue));
        }

        return table.MoveToImmutable();
    }

    private static double Calculate(SvgTransferFunctionElement element, double input)
    {
        var values = element.TableValues;
        switch (element.Type)
        {
            case SvgTransferFunctionKind.Identity:
                return input;
            case SvgTransferFunctionKind.Table:
                if (values.IsEmpty)
                {
                    return input;
                }

                var place = input * (values.Length - 1);
                var index = (int)place;
                var start = values[index];
                var end = values[int.Min(index + 1, values.Length - 1)];
                return start + ((place - index) * (end - start));
            case SvgTransferFunctionKind.Discrete:
                return values.IsEmpty
                    ? input
                    : values[int.Min((int)(input * values.Length), values.Length - 1)];
            case SvgTransferFunctionKind.Linear:
                return (element.Slope * input) + element.Intercept;
            case SvgTransferFunctionKind.Gamma:
                return (element.Amplitude * Math.Pow(input, element.Exponent)) + element.Offset;
            default:
                throw new ArgumentException("The type of the function is not defined.", nameof(element));
        }
    }
}
