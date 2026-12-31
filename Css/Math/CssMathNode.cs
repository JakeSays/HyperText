// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Text;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Math;

// A part of a calculation. A node never changes, so several calculations can share it.
internal abstract class CssMathNode
{
    public CssMathCategory Category { get; }

    // The type of the result. It is more precise than the category, because it contains the powers
    // of all base types.
    public virtual CssMathType Type => CssMathType.Create(Category);

    // The unit of the result, or "Unknown" if the parts have different units.
    public abstract CssUnit Unit { get; }

    // Whether the calculation needs the layout, even if its result is only a number.
    public virtual bool InvolvesLayout => Category is CssMathCategory.Percentage or CssMathCategory.LengthPercentage;

    // Whether the text is valid as a value on its own, so that "calc()" around it is not necessary.
    public virtual bool IsFunction => false;

    // Whether the result can be different for each element, apart from its fonts and containers.
    public virtual bool DependsOnElement => false;

    public virtual bool HasRandom => false;

    // Whether the result is the same everywhere in a document. The size of the window does not
    // matter here.
    public virtual bool IsIndependent => true;

    protected CssMathNode(CssMathCategory category)
    {
        Category = category;
    }

    // The result in the canonical unit, or null if it depends on something that the parser does not
    // know.
    public abstract double? FindKnownNumber();

    // Replaces everything that depends on the element, except percentages.
    public virtual CssMathNode Compute(CssValueContext context)
    {
        return this;
    }

    // The result in the canonical unit, after all other parts were computed.
    public abstract double Evaluate(CssMathInputs inputs);

    public abstract void AppendTo(StringBuilder output);

    // Appends the text for an argument of a function, which does not need parentheses around all of
    // it.
    public void AppendArgumentTo(StringBuilder output)
    {
        var start = output.Length;
        AppendTo(output);
        if (output[start] is '(')
        {
            output.Remove(start, 1);
            output.Length--;
        }
    }

    public override string ToString()
    {
        var output = new StringBuilder();
        AppendTo(output);
        return output.ToString();
    }
}
