// Copyright 2019 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Text;
using Std.Html.Css.Math;
using Std.Html.Css.Syntax;

namespace Std.Html.Css.Values;

// A calculation as a value, such as "calc(100% - 10px)".
internal sealed class CssMathValue : CssValue
{
    public CssMathNode Node { get; }

    // The result can be outside of the range, and becomes a valid number then.
    public CssNumberRange Range { get; }

    public CssMathCategory Category => Node.Category;

    public override bool IsIndependent => Node.IsIndependent;

    public CssMathValue(CssMathNode node, CssNumberRange range)
    {
        Node = node;
        Range = range;
    }

    public double? FindKnownNumber()
    {
        return Node.FindKnownNumber() is { } number
            ? Limit(number)
            : null;
    }

    // The result is a number if the calculation does not contain a percentage of something else.
    public override CssValue Compute(CssValueContext context)
    {
        var node = Node.Compute(context);
        if (node.FindKnownNumber() is not { } number)
        {
            return node == Node
                ? this
                : new CssMathValue(node, Range);
        }

        var unit = node.Category is CssMathCategory.Percentage
            ? CssUnit.Percentage
            : CssUnits.GetCanonicalUnit(node.Category);
        return CssNumericValue.Create(Limit(number), unit);
    }

    // Browsers treat the result of a division by zero as zero.
    public double Limit(double number)
    {
        var value = double.IsNaN(number)
            ? 0
            : double.Clamp(number, double.MinValue, double.MaxValue);
        return Range switch
        {
            CssNumberRange.All => value,
            CssNumberRange.NonNegative => double.Max(value, 0),
            CssNumberRange.Integer => RoundHalfUp(value),
            CssNumberRange.NonNegativeInteger => RoundHalfUp(double.Max(value, 0)),
            CssNumberRange.PositiveInteger => RoundHalfUp(double.Max(value, 1)),
            _ => throw new InvalidOperationException("The range is not defined."),
        };
    }

    public override void AppendTo(StringBuilder output)
    {
        if (Node.IsFunction)
        {
            Node.AppendTo(output);
            return;
        }

        output.Append("calc(");
        Node.AppendArgumentTo(output);
        output.Append(')');
    }

    private static double RoundHalfUp(double number)
    {
        return System.Math.Floor(number + 0.5);
    }
}
