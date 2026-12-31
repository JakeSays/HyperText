// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Math;

// An operator or a function with its operands. A sum of three values is an operation that has
// another one as its operand.
internal sealed class CssMathOperation : CssMathNode
{
    public CssMathOperator Operator { get; }

    public ImmutableArray<CssMathNode> Operands { get; }

    public override CssMathType Type { get; }

    // Whether the operation contains something like "1px * 1px". Such an operation stays as it is.
    public bool HasIntermediate { get; }

    public bool IsSum => Operator is CssMathOperator.Add or CssMathOperator.Subtract;

    public bool IsProduct => Operator is CssMathOperator.Multiply;

    public override CssUnit Unit => FindUnit();

    public override bool InvolvesLayout => base.InvolvesLayout || Contains(operand => operand.InvolvesLayout);

    // Chromium also puts "calc()" around these functions.
    public override bool IsFunction => !IsArithmetic(Operator) && Operator is not (
        CssMathOperator.Sine or
        CssMathOperator.Cosine or
        CssMathOperator.Tangent or
        CssMathOperator.ArcSine or
        CssMathOperator.ArcCosine or
        CssMathOperator.ArcTangent or
        CssMathOperator.PointAngle or
        CssMathOperator.Power or
        CssMathOperator.SquareRoot or
        CssMathOperator.Logarithm or
        CssMathOperator.Exponential);

    // Whether a function such as "min()" or "round()" has percentages as arguments. The result is
    // another one if they relate to a negative length.
    public bool ComparesPercentages => IsArithmetic(Operator)
        ? Contains(static operand => operand is CssMathOperation { ComparesPercentages: true })
        : Contains(static operand => operand.InvolvesLayout);

    public override bool DependsOnElement => Contains(operand => operand.DependsOnElement);

    public override bool HasRandom => Contains(operand => operand.HasRandom);

    public override bool IsIndependent => !Contains(operand => !operand.IsIndependent);

    public CssMathOperation(
        CssMathOperator mathOperator,
        CssMathCategory category,
        CssMathType type,
        ImmutableArray<CssMathNode> operands)
        : base(category)
    {
        Operator = mathOperator;
        Operands = operands;
        Type = type;
        HasIntermediate = IsArithmetic(mathOperator) && (type.IsIntermediate || Contains(HasNestedIntermediate));
    }

    // A function has the type of its result. A number keeps the hint of the arguments: "round(100%
    // / 10px)" still depends on a percentage.
    public static CssMathOperation CreateFunction(
        CssMathOperator mathOperator,
        CssMathCategory category,
        params ReadOnlySpan<CssMathNode> operands)
    {
        var type = CssMathType.Create(category);
        if (category is CssMathCategory.Number)
        {
            type = type.WithArgumentHint(FindCommonType(operands));
        }

        return new CssMathOperation(mathOperator, category, type, [.. operands]);
    }

    public static bool IsArithmetic(CssMathOperator mathOperator)
    {
        return mathOperator is
            CssMathOperator.Add or
            CssMathOperator.Subtract or
            CssMathOperator.Multiply or
            CssMathOperator.Divide or
            CssMathOperator.Invert;
    }

    // The type that all of them have when percentages count as something else. It is invalid if
    // they do not fit together.
    public static CssMathType FindCommonType(ReadOnlySpan<CssMathNode> nodes)
    {
        var type = nodes[0].Type;
        foreach (var node in nodes[1..])
        {
            type = type.Add(node.Type);
            if (!type.IsValid)
            {
                break;
            }
        }

        return type;
    }

    public override double? FindKnownNumber()
    {
        if (Type.MixesPercentages)
        {
            return null;
        }

        if (Category is not CssMathCategory.Intermediate and not CssMathCategory.Percentage
            && CssUnits.GetCanonicalUnit(Category) is CssUnit.Unknown)
        {
            return null;
        }

        var numbers = new double[Operands.Length];
        for (var i = 0; i < numbers.Length; i++)
        {
            if (Operands[i].FindKnownNumber() is not { } number)
            {
                return null;
            }

            numbers[i] = CssMathBuilder.ToDegrees(Operator, Operands[i], number);
        }

        return CssMathFunctions.Compute(Operator, numbers);
    }

    public override CssMathNode Compute(CssValueContext context)
    {
        var operands = ImmutableArray.CreateBuilder<CssMathNode>(Operands.Length);
        var hasNew = false;
        foreach (var operand in Operands)
        {
            var computed = operand.Compute(context);
            hasNew |= computed != operand;
            operands.Add(computed);
        }

        var operation = hasNew
            ? new CssMathOperation(Operator, Category, Type, operands.MoveToImmutable())
            : this;
        if (operation.ComparesPercentages || operation.FindKnownNumber() is not { } number)
        {
            // After the units are known, all lengths of a sum can become one.
            return CssMathSum.Create(operation)?.ToNode() ?? operation;
        }

        var unit = Category is CssMathCategory.Percentage
            ? CssUnit.Percentage
            : CssUnits.GetCanonicalUnit(Category);
        return unit is CssUnit.Unknown
            ? operation
            : CssMathNumber.Create(number, unit);
    }

    public override double Evaluate(CssMathInputs inputs)
    {
        if (Operator is CssMathOperator.CalculatedSize)
        {
            return Operands[1].Evaluate(inputs);
        }

        var numbers = new double[Operands.Length];
        for (var i = 0; i < numbers.Length; i++)
        {
            // The word "none" in "clamp()" stands for the absence of a limit.
            var number = CssMathBuilder.IsNoLimit(Operands[i])
                ? GetMissingLimit(i)
                : Operands[i].Evaluate(inputs);
            numbers[i] = CssMathBuilder.ToDegrees(Operator, Operands[i], number);
        }

        return CssMathFunctions.Compute(Operator, numbers);
    }

    public override void AppendTo(StringBuilder output)
    {
        switch (Operator)
        {
            case CssMathOperator.Add:
            case CssMathOperator.Subtract:
            case CssMathOperator.Multiply:
                AppendTerms(output);
                break;
            case CssMathOperator.Invert:
                output.Append("(1 / ");
                Operands[0].AppendTo(output);
                output.Append(')');
                break;
            case CssMathOperator.RoundNearest:
                AppendRounding(output, "");
                break;
            case CssMathOperator.RoundUp:
                AppendRounding(output, "up, ");
                break;
            case CssMathOperator.RoundDown:
                AppendRounding(output, "down, ");
                break;
            case CssMathOperator.RoundToZero:
                AppendRounding(output, "to-zero, ");
                break;
            case CssMathOperator.Minimum:
            case CssMathOperator.Maximum:
            case CssMathOperator.Clamp:
            case CssMathOperator.Modulo:
            case CssMathOperator.Remainder:
            case CssMathOperator.Sine:
            case CssMathOperator.Cosine:
            case CssMathOperator.Tangent:
            case CssMathOperator.ArcSine:
            case CssMathOperator.ArcCosine:
            case CssMathOperator.ArcTangent:
            case CssMathOperator.PointAngle:
            case CssMathOperator.Power:
            case CssMathOperator.SquareRoot:
            case CssMathOperator.Hypotenuse:
            case CssMathOperator.Logarithm:
            case CssMathOperator.Exponential:
            case CssMathOperator.AbsoluteValue:
            case CssMathOperator.Sign:
            case CssMathOperator.Progress:
            case CssMathOperator.CalculatedSize:
                output.Append(GetFunctionName(Operator)).Append('(');
                AppendArguments(output, Operands.Length);
                break;
            case CssMathOperator.Divide:
            default:
                // A division is a multiplication with an inverted number.
                throw new InvalidOperationException("The operator does not have a text.");
        }
    }

    // The first operand of "clamp()" is the minimum, and the last one is the maximum.
    private static double GetMissingLimit(int index)
    {
        return index == 0
            ? double.NegativeInfinity
            : double.PositiveInfinity;
    }

    private static string GetFunctionName(CssMathOperator mathOperator)
    {
        return mathOperator switch
        {
            CssMathOperator.Minimum => "min",
            CssMathOperator.Maximum => "max",
            CssMathOperator.Clamp => "clamp",
            CssMathOperator.Modulo => "mod",
            CssMathOperator.Remainder => "rem",
            CssMathOperator.Sine => "sin",
            CssMathOperator.Cosine => "cos",
            CssMathOperator.Tangent => "tan",
            CssMathOperator.ArcSine => "asin",
            CssMathOperator.ArcCosine => "acos",
            CssMathOperator.ArcTangent => "atan",
            CssMathOperator.PointAngle => "atan2",
            CssMathOperator.Power => "pow",
            CssMathOperator.SquareRoot => "sqrt",
            CssMathOperator.Hypotenuse => "hypot",
            CssMathOperator.Logarithm => "log",
            CssMathOperator.Exponential => "exp",
            CssMathOperator.AbsoluteValue => "abs",
            CssMathOperator.Sign => "sign",
            CssMathOperator.Progress => "progress",
            CssMathOperator.CalculatedSize => "calc-size",
            _ => throw new ArgumentOutOfRangeException(nameof(mathOperator), mathOperator, "The operator does not have a name."),
        };
    }

    private static bool HasNestedIntermediate(CssMathNode node)
    {
        return node is CssMathOperation { HasIntermediate: true };
    }

    private bool Contains(Predicate<CssMathNode> predicate)
    {
        foreach (var operand in Operands)
        {
            if (predicate(operand))
            {
                return true;
            }
        }

        return false;
    }

    private void AppendRounding(StringBuilder output, string direction)
    {
        output.Append("round(").Append(direction);

        // A step of 1 is the default for numbers.
        var hasDefaultStep = Operands[0].Category is CssMathCategory.Number
            && Operands[1] is CssMathNumber { Category: CssMathCategory.Number, Number: 1 };
        var count = hasDefaultStep
            ? 1
            : 2;
        AppendArguments(output, count);
    }

    private void AppendArguments(StringBuilder output, int count)
    {
        for (var i = 0; i < count; i++)
        {
            if (i > 0)
            {
                output.Append(", ");
            }

            Operands[i].AppendArgumentTo(output);
        }

        output.Append(')');
    }

    private void AppendTerms(StringBuilder output)
    {
        var terms = CssMathTerms.Sort(this);
        if (terms.Count == 1)
        {
            // The operation contains something like "1px * 1px", which cannot be sorted.
            terms = [new CssMathTerm(CssMathOperator.Multiply, Operands[0]), new CssMathTerm(Operator, Operands[1])];
        }

        output.Append('(');
        var first = terms[0].Operator is CssMathOperator.Subtract
            ? CssMathTerms.Negate(terms[0].Node)
            : terms[0].Node;
        first.AppendTo(output);
        for (var i = 1; i < terms.Count; i++)
        {
            AppendTerm(output, terms[i].Operator, terms[i].Node);
        }

        output.Append(')');
    }

    private static void AppendTerm(StringBuilder output, CssMathOperator mathOperator, CssMathNode node)
    {
        if (mathOperator is CssMathOperator.Multiply)
        {
            if (node is CssMathOperation { Operator: CssMathOperator.Invert } inverted)
            {
                output.Append(" / ");
                inverted.Operands[0].AppendTo(output);
            }
            else
            {
                output.Append(" * ");
                node.AppendTo(output);
            }

            return;
        }

        // "a + -1px" becomes "a - 1px".
        var isNegative = node is CssMathNumber { Number: < 0 };
        var isSubtracted = mathOperator is CssMathOperator.Subtract;
        var text = isNegative == isSubtracted
            ? " + "
            : " - ";
        output.Append(text);
        var term = isNegative
            ? CssMathTerms.Negate(node)
            : node;
        term.AppendTo(output);
    }

    private CssUnit FindUnit()
    {
        switch (Category)
        {
            case CssMathCategory.Number:
                return CssUnit.Number;
            case CssMathCategory.Length:
            case CssMathCategory.Percentage:
            case CssMathCategory.Angle:
            case CssMathCategory.Time:
            case CssMathCategory.Frequency:
            case CssMathCategory.Resolution:
                break;
            case CssMathCategory.LengthPercentage:
            case CssMathCategory.AnglePercentage:
            case CssMathCategory.Intermediate:
            case CssMathCategory.Identifier:
            case CssMathCategory.Other:
                return CssUnit.Unknown;
            default:
                throw new InvalidOperationException("The category is not defined.");
        }

        if (IsProduct)
        {
            if (Operands[0].Category is CssMathCategory.Number)
            {
                return Operands[1].Unit;
            }

            return Operands[1].Category is CssMathCategory.Number
                ? Operands[0].Unit
                : CssUnit.Unknown;
        }

        if (Operator is CssMathOperator.ArcSine or CssMathOperator.ArcCosine or CssMathOperator.ArcTangent or CssMathOperator.PointAngle)
        {
            return CssUnit.Degree;
        }

        var unit = Operands[0].Unit;
        return Contains(operand => operand.Unit != unit)
            ? CssUnit.Unknown
            : unit;
    }
}
