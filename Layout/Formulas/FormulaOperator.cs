// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Dom;

namespace HyperText.Layout.Formulas;

// The properties of an operator: how much space is around it, and whether it grows with the parts
// beside it. They come from its attributes and from the dictionary.
internal sealed class FormulaOperator
{
    // The unit for the space around operators: 18 of them are the size of the font.
    private const double Unit = 1.0 / 18;

    private const int NoCharacter = 0xFFFF;

    // The operators that become wider, and not higher
    private static readonly char[] WideOperators =
    [
        .. "\u003D\u005E\u005F\u007E\u00AF\u02C6\u02C7\u02C9\u02CD\u02DC\u02F7\u0302\u0332\u203E\u20D0\u20D1\u20D6\u20D7",
        .. "\u20E1\u2190\u2192\u2194\u2198\u2199\u219C\u219D\u219E\u21A0\u21A2\u21A3\u21A4\u21A6\u21A9\u21AA\u21AB\u21AC",
        .. "\u21AD\u21B4\u21B9\u21BC\u21BD\u21C0\u21C1\u21C4\u21C6\u21C7\u21C9\u21CB\u21CC\u21D0\u21D2\u21D4\u21DA\u21DB",
        .. "\u21DC\u21DD\u21E0\u21E2\u21E4\u21E5\u21E6\u21E8\u21F0\u21F6\u21FD\u21FE\u21FF\u23B4\u23B5\u23DC\u23DD\u23DE",
        .. "\u23DF\u23E0\u23E1\u2500\u27F5\u27F6\u27F7\u27F8\u27F9\u27FA\u27FB\u27FC\u27FD\u27FE\u27FF\u290C\u290D\u290E",
        .. "\u290F\u2910\u294E\u2950\u2952\u2953\u2956\u2957\u295A\u295B\u295E\u295F\u2B45\u2B46\uFE35\uFE36\uFE37\uFE38",
    ];

    // The only character of the operator, or a number that does not stand for one
    public int Character { get; }

    public bool HasCharacter => Character != NoCharacter;

    // Whether the operator becomes as high or wide as the parts beside it.
    public bool IsStretchy { get; }

    // Whether both halves of a high operator are equal, relative to the lines of fractions.
    public bool IsSymmetric { get; }

    // Whether the operator is larger in a formula with a paragraph of its own.
    public bool IsLarge { get; }

    // Whether the limits below and above the operator are beside it in a line of text.
    public bool HasMovableLimits { get; }

    // Whether the operator becomes higher, and not wider.
    public bool IsVertical { get; }

    // The usual space, relative to the size of the font
    public double LeadingSpace { get; }

    public double TrailingSpace { get; }

    // The text is null if the element also contains other elements.
    public FormulaOperator(Element element, string? text)
    {
        Character = FindCharacter(text);
        IsVertical = !IsWide(Character);
        var category = FindCategory(element, text ?? "");
        IsStretchy = FindAttribute(element, "stretchy") ?? category is OperatorCategory.A or OperatorCategory.FG or OperatorCategory.I;
        IsSymmetric = FindAttribute(element, "symmetric") ?? category is OperatorCategory.FG or OperatorCategory.H or OperatorCategory.J;
        IsLarge = FindAttribute(element, "largeop") ?? category is OperatorCategory.H or OperatorCategory.J;
        HasMovableLimits = FindAttribute(element, "movablelimits") ?? category is OperatorCategory.J;
        LeadingSpace = CountLeadingUnits(category) * Unit;
        TrailingSpace = CountTrailingUnits(category) * Unit;
    }

    private static int CountLeadingUnits(OperatorCategory category)
    {
        return category switch
        {
            OperatorCategory.None or OperatorCategory.Usual or OperatorCategory.A => 5,
            OperatorCategory.B => 4,
            OperatorCategory.C or OperatorCategory.H or OperatorCategory.J or OperatorCategory.L => 3,
            OperatorCategory.DEK or OperatorCategory.FG or OperatorCategory.I or OperatorCategory.M => 0,
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, "The category is not defined."),
        };
    }

    // Only the last two categories have different spaces on both sides.
    private static int CountTrailingUnits(OperatorCategory category)
    {
        return category switch
        {
            OperatorCategory.L => 0,
            OperatorCategory.M => 3,
            OperatorCategory.None or OperatorCategory.Usual or OperatorCategory.A or
            OperatorCategory.B or
            OperatorCategory.C or OperatorCategory.H or OperatorCategory.J or
            OperatorCategory.DEK or OperatorCategory.FG or OperatorCategory.I => CountLeadingUnits(category),
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, "The category is not defined."),
        };
    }

    // The value of an attribute that is either "true" or "false". Everything else is not valid, and
    // the result is null then.
    public static bool? FindAttribute(Element element, string name)
    {
        var value = element.GetAttribute(name);
        if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)
            ? false
            : null;
    }

    private static int FindCharacter(string? text)
    {
        switch (text)
        {
            case [var single] when !char.IsSurrogate(single):
                return single;
            case [var high, var low] when char.IsSurrogatePair(high, low):
                return char.ConvertToUtf32(high, low);
            default:
                return NoCharacter;
        }
    }

    private static bool IsWide(int character)
    {
        const int FirstArabicOperator = 0x1EEF0;
        const int LastArabicOperator = 0x1EEF1;
        return character is FirstArabicOperator or LastArabicOperator
            || (character <= char.MaxValue && Array.BinarySearch(WideOperators, (char)character) >= 0);
    }

    private static OperatorCategory FindCategory(Element element, string text)
    {
        if (text.Length == 0)
        {
            return OperatorCategory.None;
        }

        var explicitForm = FindExplicitForm(element);
        var form = explicitForm ?? FindForm(element);
        var category = OperatorDictionary.Find(text, form);
        if (category is not OperatorCategory.None || explicitForm is not null)
        {
            return category;
        }

        // The dictionary often has only one form of an operator, and that one is better than
        // nothing.
        foreach (var otherForm in (ReadOnlySpan<OperatorForm>)[OperatorForm.Infix, OperatorForm.Postfix, OperatorForm.Prefix])
        {
            category = OperatorDictionary.Find(text, otherForm);
            if (category is not OperatorCategory.None)
            {
                return category;
            }
        }

        return OperatorCategory.None;
    }

    private static OperatorForm? FindExplicitForm(Element element)
    {
        var value = element.GetAttribute("form");
        if (string.Equals(value, "prefix", StringComparison.OrdinalIgnoreCase))
        {
            return OperatorForm.Prefix;
        }

        if (string.Equals(value, "infix", StringComparison.OrdinalIgnoreCase))
        {
            return OperatorForm.Infix;
        }

        return string.Equals(value, "postfix", StringComparison.OrdinalIgnoreCase)
            ? OperatorForm.Postfix
            : null;
    }

    private static OperatorForm FindForm(Element element)
    {
        var isFirst = element.PreviousElementSibling is null;
        var isLast = element.NextElementSibling is null;
        if (isFirst == isLast)
        {
            return OperatorForm.Infix;
        }

        return isFirst
            ? OperatorForm.Prefix
            : OperatorForm.Postfix;
    }
}
