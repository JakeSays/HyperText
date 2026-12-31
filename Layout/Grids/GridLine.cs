// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Values;

namespace HyperText.Layout.Grids;

// The value of a property such as "grid-row-start"
internal readonly struct GridLine
{
    public static readonly GridLine Automatic = new();
    public static readonly GridLine SingleTrack = new(GridLineKind.Span, 1, null);

    public GridLineKind Kind { get; }

    // The number of the line, or the size of the span. Negative numbers count from the end of the
    // grid.
    public int Number { get; }

    public string? Name { get; }

    public bool IsAutomatic => Kind is GridLineKind.Automatic;

    public bool IsSpan => Kind is GridLineKind.Span;

    // Whether only the opposite edge of the item leads to the line.
    public bool DependsOnOppositeEdge => IsAutomatic || IsSpan;

    private GridLine(GridLineKind kind, int number, string? name)
    {
        Kind = kind;
        Number = number;
        Name = name;
    }

    public static GridLine Create(CssValue value)
    {
        switch (value)
        {
            case CssKeywordValue { Keyword: CssValueKeyword.Auto }:
                return Automatic;
            case CssIdentifierValue identifier:
                return new GridLine(GridLineKind.Name, 1, identifier.Name);
            case CssNumericValue or CssMathValue:
                return new GridLine(GridLineKind.Line, FindLineNumber(value), null);
            case CssListValue list:
                return Create(list);
            default:
                throw new ArgumentException($"The value '{value}' is not a line of a grid.", nameof(value));
        }
    }

    private static GridLine Create(CssListValue list)
    {
        var isSpan = false;
        var number = 1;
        string? name = null;
        foreach (var value in list.Values)
        {
            switch (value)
            {
                case CssKeywordValue { Keyword: CssValueKeyword.Span }:
                    isSpan = true;
                    break;
                case CssIdentifierValue identifier:
                    name = identifier.Name;
                    break;
                default:
                    number = isSpan
                        ? int.Max(GridNumbers.Create(value), 1)
                        : FindLineNumber(value);
                    break;
            }
        }

        var kind = isSpan
            ? GridLineKind.Span
            : GridLineKind.Line;
        return new GridLine(kind, number, name);
    }

    // A calculation can result in zero, although a line with this number does not exist.
    private static int FindLineNumber(CssValue value)
    {
        var number = GridNumbers.Create(value);
        return number == 0
            ? 1
            : number;
    }
}
