// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css.Syntax;

namespace HyperText.Css.Math;

// Treats nested sums, or nested products, as one list of terms.
internal static class CssMathTerms
{
    // The terms in their order in the text. In "a - (b + c)", the last two are both subtracted.
    public static List<CssMathTerm> Collect(CssMathOperation root)
    {
        var firstOperator = root.IsProduct
            ? CssMathOperator.Multiply
            : CssMathOperator.Add;
        var terms = new List<CssMathTerm>();
        var pending = new Stack<CssMathTerm>();
        pending.Push(new CssMathTerm(firstOperator, root));
        while (pending.TryPop(out var term))
        {
            if (term.Node is CssMathOperation operation && CanEnter(operation, term.Operator))
            {
                var secondOperator = CombineSigns(term.Operator, operation.Operator);
                pending.Push(new CssMathTerm(secondOperator, operation.Operands[1]));
                pending.Push(new CssMathTerm(term.Operator, operation.Operands[0]));
            }
            else
            {
                terms.Add(term);
            }
        }

        return terms;
    }

    // The terms in the order for the text of a value: the number, the percentage, other units by
    // name, and then the rest.
    public static List<CssMathTerm> Sort(CssMathOperation root)
    {
        var numbers = new List<CssMathTerm>();
        var others = new List<CssMathTerm>();
        foreach (var term in Collect(root))
        {
            var list = term.Node is CssMathNumber
                ? numbers
                : others;
            list.Add(term);
        }

        // The usual sort methods can change the order of equal units.
        for (var i = 1; i < numbers.Count; i++)
        {
            var term = numbers[i];
            var position = i;
            while (position > 0 && CompareUnits(numbers[position - 1], term) > 0)
            {
                numbers[position] = numbers[position - 1];
                position--;
            }

            numbers[position] = term;
        }

        numbers.AddRange(others);
        return numbers;
    }

    // Only a plain number can have the other sign.
    public static CssMathNode Negate(CssMathNode node)
    {
        return node is CssMathNumber number
            ? CssMathNumber.Create(-number.Number, number.Unit)
            : node;
    }

    // An operation with "1px * 1px" inside of it stays together, because the order matters for its
    // type.
    private static bool CanEnter(CssMathOperation operation, CssMathOperator mathOperator)
    {
        if (operation.HasIntermediate)
        {
            return false;
        }

        return mathOperator is CssMathOperator.Multiply
            ? operation.IsProduct
            : operation.IsSum;
    }

    private static CssMathOperator CombineSigns(CssMathOperator outerOperator, CssMathOperator innerOperator)
    {
        if (outerOperator is not CssMathOperator.Subtract)
        {
            return innerOperator;
        }

        return innerOperator is CssMathOperator.Subtract
            ? CssMathOperator.Add
            : CssMathOperator.Subtract;
    }

    private static int CompareUnits(CssMathTerm first, CssMathTerm second)
    {
        var firstUnit = ((CssMathNumber)first.Node).CommonUnit;
        var secondUnit = ((CssMathNumber)second.Node).CommonUnit;
        var firstRank = GetRank(firstUnit);
        var secondRank = GetRank(secondUnit);
        return firstRank == secondRank
            ? string.CompareOrdinal(CssUnits.GetText(firstUnit), CssUnits.GetText(secondUnit))
            : firstRank - secondRank;
    }

    private static int GetRank(CssUnit unit)
    {
        return unit switch
        {
            CssUnit.Number => 0,
            CssUnit.Percentage => 1,
            _ => 2,
        };
    }
}
