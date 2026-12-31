// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.Syntax;

namespace HyperText.Css.Math;

// The two arguments of "calc-size()" in a form that allows to add two of them. The first one is a
// word such as "auto" or "any", or it is "100%".
internal sealed class CssCalculatedSize
{
    private const double FullPercentage = 100;

    private static readonly CssMathKeyword Size = new(CssValueKeyword.Size, CssMathKeywordKind.Size);

    public CssMathNode Basis { get; }

    public CssMathNode Calculation { get; }

    private bool IsAny => Basis is CssMathKeyword { Keyword: CssValueKeyword.Any };

    private CssCalculatedSize(CssMathNode basis, CssMathNode calculation)
    {
        Basis = basis;
        Calculation = calculation;
    }

    public static bool IsCalculatedSize(CssMathNode node)
    {
        return node is CssMathOperation { Operator: CssMathOperator.CalculatedSize };
    }

    // Moves everything from the first argument to the second one. The result is null if the
    // calculation would have more parts than the maximum. This can only happen if the word "size"
    // is in it very often.
    public static CssCalculatedSize? Create(CssMathOperation operation, int maximumCount)
    {
        // The first argument can be another function of the same kind.
        var calculations = new Stack<CssMathNode>();
        var basis = (CssMathNode)operation;
        while (basis is CssMathOperation { Operator: CssMathOperator.CalculatedSize, Operands: [var innerBasis, var innerCalculation] })
        {
            calculations.Push(innerCalculation);
            basis = innerBasis;
        }

        var isSimple = basis is CssMathKeyword or CssMathNumber { Unit: CssUnit.Percentage, Number: FullPercentage };
        var calculation = isSimple
            ? Size
            : ReplacePercentages(basis);
        var hasPercentage = !isSimple && calculation != basis;
        var count = 1L;
        foreach (var outerCalculation in calculations)
        {
            count = CountParts(outerCalculation) + (CountSizes(outerCalculation) * count);
            if (count > maximumCount)
            {
                return null;
            }

            calculation = ReplaceSize(outerCalculation, calculation);
        }

        if (!isSimple)
        {
            basis = hasPercentage
                ? CssMathNumber.Create(FullPercentage, CssUnit.Percentage)
                : new CssMathKeyword(CssValueKeyword.Any, CssMathKeywordKind.Size);
        }

        return new CssCalculatedSize(basis, calculation);
    }

    // The first argument for both together, or null if they relate to different sizes.
    public CssMathNode? FindCommonBasis(CssCalculatedSize other)
    {
        if (IsAny || Basis.ToString() == other.Basis.ToString())
        {
            return other.Basis;
        }

        return other.IsAny
            ? Basis
            : null;
    }

    private static CssMathNode ReplaceSize(CssMathNode node, CssMathNode replacement)
    {
        return node switch
        {
            CssMathKeyword { Kind: CssMathKeywordKind.Size, Keyword: CssValueKeyword.Size } => replacement,
            CssMathOperation operation => ReplaceOperands(operation, operand => ReplaceSize(operand, replacement)),
            _ => node,
        };
    }

    // A percentage relates to a size that is a percentage of 100 then.
    private static CssMathNode ReplacePercentages(CssMathNode node)
    {
        return node switch
        {
            CssMathNumber { Unit: CssUnit.Percentage } percentage =>
                CssMathBuilder.CreateArithmetic(Size, CssMathNumber.Create(percentage.Number / FullPercentage, CssUnit.Number), CssMathOperator.Multiply) ?? node,
            CssMathOperation operation => ReplaceOperands(operation, ReplacePercentages),
            _ => node,
        };
    }

    // The same object is the result if nothing has changed.
    private static CssMathOperation ReplaceOperands(CssMathOperation operation, Func<CssMathNode, CssMathNode> replace)
    {
        var operands = ImmutableArray.CreateBuilder<CssMathNode>(operation.Operands.Length);
        var hasChanged = false;
        foreach (var operand in operation.Operands)
        {
            var newOperand = replace(operand);
            hasChanged |= newOperand != operand;
            operands.Add(newOperand);
        }

        return hasChanged
            ? new CssMathOperation(operation.Operator, operation.Category, operation.Type, operands.MoveToImmutable())
            : operation;
    }

    private static long CountParts(CssMathNode node)
    {
        var count = 1L;
        if (node is CssMathOperation operation)
        {
            foreach (var operand in operation.Operands)
            {
                count += CountParts(operand);
            }
        }

        return count;
    }

    private static long CountSizes(CssMathNode node)
    {
        if (node is not CssMathOperation operation)
        {
            return node is CssMathKeyword { Kind: CssMathKeywordKind.Size, Keyword: CssValueKeyword.Size }
                ? 1
                : 0;
        }

        var count = 0L;
        foreach (var operand in operation.Operands)
        {
            count += CountSizes(operand);
        }

        return count;
    }
}
