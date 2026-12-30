// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Text;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Math;

// A random value between two others: "random(--key, 10px, 100px, 5px)".
internal sealed class CssMathRandom : CssMathNode
{
    public CssRandomKey Key { get; }

    public CssMathNode Minimum { get; }

    public CssMathNode Maximum { get; }

    // The result is the minimum plus a multiple of this.
    public CssMathNode? Step { get; }

    public override CssUnit Unit => Minimum.Unit == Maximum.Unit && (Step is null || Step.Unit == Minimum.Unit)
        ? Minimum.Unit
        : CssUnit.Unknown;

    public override bool IsFunction => true;

    public override bool DependsOnElement => true;

    public override bool HasRandom => true;

    public override bool IsIndependent => Key.FixedNumber is not null
        && Minimum.IsIndependent
        && Maximum.IsIndependent
        && Step is null or { IsIndependent: true };

    public CssMathRandom(CssMathCategory category, CssRandomKey key, CssMathNode minimum, CssMathNode maximum, CssMathNode? step)
        : base(category)
    {
        Key = key;
        Minimum = minimum;
        Maximum = maximum;
        Step = step;
    }

    public override double? FindKnownNumber()
    {
        var position = Key.FixedNumber switch
        {
            CssNumericValue number => number.Number,
            CssMathValue calculation => calculation.FindKnownNumber(),
            _ => null,
        };
        if (position is null || Minimum.FindKnownNumber() is not { } minimum || Maximum.FindKnownNumber() is not { } maximum)
        {
            return null;
        }

        if (Step is null)
        {
            return Compute(position.Value, minimum, maximum, null);
        }

        return Step.FindKnownNumber() is { } step
            ? Compute(position.Value, minimum, maximum, step)
            : null;
    }

    public override CssMathNode Compute(CssValueContext context)
    {
        var minimum = Minimum.Compute(context);
        var maximum = Maximum.Compute(context);
        var step = Step?.Compute(context);
        var position = Key.FixedNumber?.Compute(context) is CssNumericValue number
            ? number.Number
            : context.GetRandomNumber(Key);
        var fixedKey = new CssRandomKey(CssNumericValue.Create(position, CssUnit.Number));
        var computed = new CssMathRandom(Category, fixedKey, minimum, maximum, step);
        return computed.FindKnownNumber() is { } result
            ? CssMathNumber.Create(result, minimum.Unit)
            : computed;
    }

    public override double Evaluate(CssMathInputs inputs)
    {
        var position = Key.FixedNumber is CssNumericValue number
            ? number.Number
            : CssMathFunctions.NotANumber;
        return Compute(position, Minimum.Evaluate(inputs), Maximum.Evaluate(inputs), Step?.Evaluate(inputs));
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("random(");
        var start = output.Length;
        Key.AppendTo(output);
        if (output.Length > start)
        {
            output.Append(", ");
        }

        Minimum.AppendTo(output);
        output.Append(", ");
        Maximum.AppendTo(output);
        if (Step is not null)
        {
            output.Append(", ");
            Step.AppendTo(output);
        }

        output.Append(')');
    }

    // The position is from 0 to 1, but never 1 itself.
    public static double Compute(double position, double minimum, double maximum, double? step)
    {
        var end = double.Max(minimum, maximum);
        if (double.IsInfinity(minimum))
        {
            return minimum;
        }

        var range = end - minimum;
        if (!double.IsFinite(range) || step is double.NaN)
        {
            return CssMathFunctions.NotANumber;
        }

        if (step is null or <= 0)
        {
            return minimum + (position * range);
        }

        if (double.IsInfinity(step.Value))
        {
            return minimum;
        }

        var stepCount = System.Math.Floor(range / step.Value);
        return minimum + (System.Math.Floor(position * (stepCount + 1)) * step.Value);
    }
}
