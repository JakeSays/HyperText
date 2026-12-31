// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Css.Syntax;

namespace HyperText.Css.Math;

// Creates the parts of a calculation in their simplest form. A result of null means that the types
// of the operands do not fit together.
internal static class CssMathBuilder
{
    // The argument of a trigonometric function is an angle or a number in radians. The functions
    // compute with degrees.
    public static double ToDegrees(CssMathOperator mathOperator, CssMathNode operand, double number)
    {
        return mathOperator is CssMathOperator.Sine or CssMathOperator.Cosine or CssMathOperator.Tangent
            && operand.Category is CssMathCategory.Number
                ? number * CssMathFunctions.DegreesPerRadian
                : number;
    }

    public static CssMathNode? CreateArithmetic(CssMathNode left, CssMathNode right, CssMathOperator mathOperator)
    {
        if (IsNoLimit(left) || IsNoLimit(right))
        {
            return null;
        }

        return Distribute(left, right, mathOperator)
            ?? ComputeArithmetic(left, right, mathOperator)
            ?? CreateOperation(left, right, mathOperator);
    }

    // Combines all numbers with the same unit: "1em + 1px + 1em" becomes "2em + 1px".
    public static CssMathNode? Simplify(CssMathNode node)
    {
        if (node is not CssMathOperation { HasIntermediate: false } operation || !(operation.IsSum || operation.IsProduct))
        {
            return node;
        }

        var terms = CssMathTerms.Collect(operation);
        return operation.IsProduct
            ? SimplifyProduct(terms)
            : SimplifySum(terms);
    }

    public static CssMathNode? CreateMinimum(params ReadOnlySpan<CssMathNode> operands)
    {
        return CreateComparison(CssMathOperator.Minimum, operands);
    }

    public static CssMathNode? CreateMaximum(params ReadOnlySpan<CssMathNode> operands)
    {
        return CreateComparison(CssMathOperator.Maximum, operands);
    }

    public static CssMathNode? CreateClamp(CssMathNode minimum, CssMathNode value, CssMathNode maximum)
    {
        if (IsNoLimit(value))
        {
            return null;
        }

        var hasMinimum = !IsNoLimit(minimum);
        var hasMaximum = !IsNoLimit(maximum);
        if (hasMinimum && hasMaximum)
        {
            return CreateComparison(CssMathOperator.Clamp, minimum, value, maximum);
        }

        if (hasMinimum)
        {
            return CreateMaximum(minimum, value);
        }

        return hasMaximum
            ? CreateMinimum(value, maximum)
            : value;
    }

    // Rounding and remainders.
    public static CssMathNode? CreateStepped(CssMathOperator mathOperator, CssMathNode number, CssMathNode step)
    {
        var category = FindCommonCategory(number, step);
        if (category is CssMathCategory.Other)
        {
            return null;
        }

        return Compute(mathOperator, CssUnits.GetCanonicalUnit(number.Category), number, step)
            ?? CssMathOperation.CreateFunction(mathOperator, category, number, step);
    }

    // The functions that turn an angle into a number.
    public static CssMathNode? CreateTrigonometric(CssMathOperator mathOperator, CssMathNode operand)
    {
        return operand.Category is CssMathCategory.Number or CssMathCategory.Angle
            ? CreateFunction(mathOperator, CssMathCategory.Number, operand)
            : null;
    }

    // The functions that turn a number into an angle.
    public static CssMathNode? CreateInverseTrigonometric(CssMathOperator mathOperator, CssMathNode operand)
    {
        return operand.Category is CssMathCategory.Number
            ? CreateFunction(mathOperator, CssMathCategory.Angle, operand)
            : null;
    }

    public static CssMathNode? CreatePointAngle(CssMathNode y, CssMathNode x)
    {
        return y.Category == x.Category
            ? CreateFunction(CssMathOperator.PointAngle, CssMathCategory.Angle, y, x)
            : null;
    }

    public static CssMathNode? CreatePower(CssMathNode number, CssMathNode exponent)
    {
        return IsPossibleArgument(number) && FindCommonCategory(number, exponent) is CssMathCategory.Number
            ? CreateFunction(CssMathOperator.Power, CssMathCategory.Number, number, exponent)
            : null;
    }

    public static CssMathNode? CreateSquareRoot(CssMathNode number)
    {
        if (!IsPossibleArgument(number))
        {
            return null;
        }

        // Chromium does not check the type of an operand whose value it cannot compute.
        if (!CanCompute(number))
        {
            return CssMathOperation.CreateFunction(CssMathOperator.SquareRoot, number.Category, number);
        }

        return number.Category is CssMathCategory.Number
            ? Compute(CssMathOperator.SquareRoot, CssUnit.Number, number)
            : null;
    }

    public static CssMathNode? CreateExponential(CssMathNode exponent)
    {
        if (!IsPossibleArgument(exponent))
        {
            return null;
        }

        // The same is true here.
        if (!CanCompute(exponent))
        {
            return CssMathOperation.CreateFunction(CssMathOperator.Exponential, CssMathCategory.Number, exponent);
        }

        return exponent.Category is CssMathCategory.Number
            ? Compute(CssMathOperator.Exponential, CssUnit.Number, exponent)
            : null;
    }

    public static CssMathNode? CreateHypotenuse(params ReadOnlySpan<CssMathNode> operands)
    {
        var category = FindCommonCategory(operands);
        if (!IsPossibleArgument(operands[0]) || category is CssMathCategory.Other)
        {
            return null;
        }

        return Compute(CssMathOperator.Hypotenuse, CssUnits.GetCanonicalUnit(operands[0].Category), operands)
            ?? CssMathOperation.CreateFunction(CssMathOperator.Hypotenuse, category, operands);
    }

    // The second operand is the base.
    public static CssMathNode? CreateLogarithm(params ReadOnlySpan<CssMathNode> operands)
    {
        foreach (var operand in operands)
        {
            if (operand.Category is not CssMathCategory.Number)
            {
                return null;
            }
        }

        return CreateFunction(CssMathOperator.Logarithm, CssMathCategory.Number, operands);
    }

    public static CssMathNode? CreateAbsoluteValue(CssMathNode operand)
    {
        if (!IsPossibleArgument(operand))
        {
            return null;
        }

        return Compute(CssMathOperator.AbsoluteValue, operand.Unit, operand)
            ?? CssMathOperation.CreateFunction(CssMathOperator.AbsoluteValue, operand.Category, operand);
    }

    public static CssMathNode? CreateSign(CssMathNode operand)
    {
        return IsPossibleArgument(operand)
            ? CreateFunction(CssMathOperator.Sign, CssMathCategory.Number, operand)
            : null;
    }

    public static CssMathNode? CreateProgress(CssMathNode value, CssMathNode start, CssMathNode end)
    {
        if (!IsPossibleArgument(value) || value.Category != start.Category || value.Category != end.Category)
        {
            return null;
        }

        // The size of the unit does not matter if all three have the same one.
        if (value is CssMathNumber valueNumber
            && start is CssMathNumber startNumber
            && end is CssMathNumber endNumber
            && valueNumber.CommonUnit == startNumber.CommonUnit
            && valueNumber.CommonUnit == endNumber.CommonUnit)
        {
            var result = CssMathFunctions.Compute(CssMathOperator.Progress, valueNumber.Number, startNumber.Number, endNumber.Number);
            return CssMathNumber.Create(result, CssUnit.Number);
        }

        return CssMathOperation.CreateFunction(CssMathOperator.Progress, CssMathCategory.Number, value, start, end);
    }

    // The basis is the size of the content or a length. The calculation can contain the word "size"
    // for it.
    public static CssMathNode? CreateCalculatedSize(CssMathNode basis, CssMathNode calculation)
    {
        return IsSize(basis.Category) && IsSize(calculation.Category) && !IsCalculatedSize(calculation)
            ? CssMathOperation.CreateFunction(CssMathOperator.CalculatedSize, CssMathCategory.LengthPercentage, basis, calculation)
            : null;
    }

    public static bool IsNoLimit(CssMathNode node)
    {
        return node is CssMathKeyword { Kind: CssMathKeywordKind.NoLimit };
    }

    // Only a value itself can be a calculation with the size of the content, not a part of another
    // calculation.
    public static bool IsCalculatedSize(CssMathNode node)
    {
        return node is CssMathOperation { Operator: CssMathOperator.CalculatedSize };
    }

    // The category of a function whose arguments have to be of the same type.
    public static CssMathCategory FindCommonCategory(params ReadOnlySpan<CssMathNode> operands)
    {
        foreach (var operand in operands)
        {
            if (IsCalculatedSize(operand))
            {
                return CssMathCategory.Other;
            }
        }

        if (operands.Length == 1)
        {
            return operands[0].Category;
        }

        foreach (var operand in operands)
        {
            if (operand.Category is CssMathCategory.Other or CssMathCategory.Identifier or CssMathCategory.Intermediate)
            {
                return CssMathCategory.Other;
            }
        }

        return CssMathOperation.FindCommonType(operands).Category;
    }

    private static bool IsSize(CssMathCategory category)
    {
        return category is CssMathCategory.Length or CssMathCategory.Percentage or CssMathCategory.LengthPercentage;
    }

    private static bool IsPossibleArgument(CssMathNode node)
    {
        return !IsCalculatedSize(node) && !node.Type.IsIntermediate;
    }

    // Whether the value of a function with this operand is already known.
    private static bool CanCompute(CssMathNode operand)
    {
        return operand is not CssMathOperation && !operand.InvolvesLayout && operand.FindKnownNumber() is not null;
    }

    private static CssMathNode? Compute(CssMathOperator mathOperator, CssUnit unit, params ReadOnlySpan<CssMathNode> operands)
    {
        var numbers = new double[operands.Length];
        for (var i = 0; i < numbers.Length; i++)
        {
            if (!CanCompute(operands[i]))
            {
                return null;
            }

            var number = operands[i].FindKnownNumber().GetValueOrDefault();
            numbers[i] = ToDegrees(mathOperator, operands[i], number);
        }

        return CssMathNumber.Create(CssMathFunctions.Compute(mathOperator, numbers), unit);
    }

    private static CssMathNode CreateFunction(
        CssMathOperator mathOperator,
        CssMathCategory category,
        params ReadOnlySpan<CssMathNode> operands)
    {
        return Compute(mathOperator, CssUnits.GetCanonicalUnit(category), operands)
            ?? CssMathOperation.CreateFunction(mathOperator, category, operands);
    }

    private static CssMathNode? CreateComparison(CssMathOperator mathOperator, params ReadOnlySpan<CssMathNode> operands)
    {
        var category = FindCommonCategory(operands);
        if (category is CssMathCategory.Other)
        {
            return null;
        }

        if (Compute(mathOperator, CssUnits.GetCanonicalUnit(operands[0].Category), operands) is { } result)
        {
            return result;
        }

        return operands.Length == 1
            ? operands[0]
            : CssMathOperation.CreateFunction(mathOperator, category, operands);
    }

    // Turns "2 * (1em + 1px)" into "2em + 2px". This is only possible if the sum consists of two
    // plain numbers.
    private static CssMathNode? Distribute(CssMathNode left, CssMathNode right, CssMathOperator mathOperator)
    {
        if (mathOperator is not (CssMathOperator.Multiply or CssMathOperator.Divide)
            || left.Category is CssMathCategory.Intermediate
            || right.Category is CssMathCategory.Intermediate)
        {
            return null;
        }

        if (IsPlainNumber(right) && left is CssMathOperation { IsSum: true } leftSum)
        {
            return Distribute(leftSum, right, mathOperator);
        }

        return mathOperator is CssMathOperator.Multiply && IsPlainNumber(left) && right is CssMathOperation { IsSum: true } rightSum
            ? Distribute(rightSum, left, mathOperator)
            : null;
    }

    private static CssMathNode? Distribute(CssMathOperation sum, CssMathNode factor, CssMathOperator mathOperator)
    {
        if (sum.Operands[0] is not CssMathNumber || sum.Operands[1] is not CssMathNumber)
        {
            return null;
        }

        var first = CreateArithmetic(sum.Operands[0], factor, mathOperator);
        var second = CreateArithmetic(sum.Operands[1], factor, mathOperator);
        return first is null || second is null
            ? null
            : CreateArithmetic(first, second, sum.Operator);
    }

    private static bool IsPlainNumber(CssMathNode node)
    {
        return node is CssMathNumber { Category: CssMathCategory.Number };
    }

    private static CssMathNumber? ComputeArithmetic(CssMathNode left, CssMathNode right, CssMathOperator mathOperator)
    {
        if (left is not CssMathNumber leftNumber || right is not CssMathNumber rightNumber)
        {
            return null;
        }

        if (mathOperator is CssMathOperator.Add or CssMathOperator.Subtract)
        {
            return leftNumber.CommonUnit == rightNumber.CommonUnit
                ? Combine(leftNumber, rightNumber, mathOperator, leftNumber.CommonUnit)
                : null;
        }

        if (IsPlainNumber(right))
        {
            return Combine(leftNumber, rightNumber, mathOperator, leftNumber.CommonUnit);
        }

        return mathOperator is CssMathOperator.Multiply && IsPlainNumber(left)
            ? Combine(leftNumber, rightNumber, mathOperator, rightNumber.CommonUnit)
            : null;
    }

    private static CssMathNumber Combine(CssMathNumber left, CssMathNumber right, CssMathOperator mathOperator, CssUnit unit)
    {
        return CssMathNumber.Create(CssMathFunctions.Compute(mathOperator, left.Number, right.Number), unit);
    }

    private static CssMathNode? CreateOperation(CssMathNode left, CssMathNode right, CssMathOperator mathOperator)
    {
        if (IsCalculatedSize(left) || IsCalculatedSize(right))
        {
            return null;
        }

        var type = mathOperator switch
        {
            CssMathOperator.Add or CssMathOperator.Subtract => left.Type.Add(right.Type),
            CssMathOperator.Multiply => left.Type.Multiply(right.Type),
            CssMathOperator.Divide => left.Type.Multiply(right.Type.Invert()),
            _ => throw new ArgumentOutOfRangeException(nameof(mathOperator), mathOperator, "The operator does not have two operands."),
        };
        var category = type.Category;
        if (category is CssMathCategory.Other)
        {
            return null;
        }

        if (mathOperator is not CssMathOperator.Divide)
        {
            return new CssMathOperation(mathOperator, category, type, [left, right]);
        }

        var inverted = CreateInverted(right);
        return left is CssMathNumber { Category: CssMathCategory.Number, Number: 1 }
            ? inverted
            : new CssMathOperation(CssMathOperator.Multiply, category, type, [left, inverted]);
    }

    private static CssMathNode CreateInverted(CssMathNode operand)
    {
        if (operand is CssMathOperation operation)
        {
            if (operation.Operator is CssMathOperator.Invert)
            {
                return operation.Operands[0];
            }
        }
        else if (operand.Category is CssMathCategory.Number && operand.FindKnownNumber() is { } number && number != 0)
        {
            return CssMathNumber.Create(1 / number, CssUnit.Number);
        }

        var category = operand.Category is CssMathCategory.Number
            ? CssMathCategory.Number
            : CssMathCategory.Intermediate;
        return new CssMathOperation(CssMathOperator.Invert, category, operand.Type.Invert(), [operand]);
    }

    private static CssMathNode? SimplifySum(List<CssMathTerm> terms)
    {
        var sums = new Dictionary<CssUnit, double>();
        foreach (var term in terms)
        {
            if (term.Node is CssMathNumber number)
            {
                var value = term.Operator is CssMathOperator.Subtract
                    ? -number.Number
                    : number.Number;
                sums[number.CommonUnit] = sums.TryGetValue(number.CommonUnit, out var sum)
                    ? sum + value
                    : value;
            }
        }

        // The sum of a unit is at the place of its first number.
        CssMathNode? result = null;
        foreach (var term in terms)
        {
            var node = term.Node;
            var mathOperator = term.Operator;
            if (node is CssMathNumber number)
            {
                if (!sums.Remove(number.CommonUnit, out var sum))
                {
                    continue;
                }

                mathOperator = double.IsNegative(sum)
                    ? CssMathOperator.Subtract
                    : CssMathOperator.Add;
                node = CssMathNumber.Create(double.Abs(sum), number.CommonUnit);
            }

            if (result is null)
            {
                result = mathOperator is CssMathOperator.Subtract
                    ? CssMathTerms.Negate(node)
                    : node;
                continue;
            }

            result = CreateArithmetic(result, node, mathOperator);
            if (result is null)
            {
                return null;
            }
        }

        return result;
    }

    private static CssMathNode? SimplifyProduct(List<CssMathTerm> terms)
    {
        var factor = 1.0;
        var products = new Dictionary<CssUnit, double>();
        foreach (var term in terms)
        {
            if (term.Node is not CssMathNumber number)
            {
                continue;
            }

            if (number.CommonUnit is CssUnit.Number)
            {
                factor *= number.Number;
            }
            else
            {
                products[number.CommonUnit] = products.TryGetValue(number.CommonUnit, out var product)
                    ? product * number.Number
                    : number.Number;
            }
        }

        CssMathNode? result = null;
        foreach (var term in terms)
        {
            var node = term.Node;
            if (node is CssMathNumber number)
            {
                // The first number with a unit includes the factor.
                if (!products.Remove(number.CommonUnit, out var product))
                {
                    continue;
                }

                node = CssMathNumber.Create(product * factor, number.CommonUnit);
                factor = 1;
            }

            if (result is null)
            {
                result = node;
                continue;
            }

            result = CreateArithmetic(result, node, CssMathOperator.Multiply);
            if (result is null)
            {
                return null;
            }
        }

        if (result is null)
        {
            return CssMathNumber.Create(factor, CssUnit.Number);
        }

        return factor == 1
            ? result
            : CreateArithmetic(result, CssMathNumber.Create(factor, CssUnit.Number), CssMathOperator.Multiply);
    }
}
