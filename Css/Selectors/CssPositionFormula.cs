// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Globalization;
using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Selectors;

// The argument of ":nth-child()" and similar pseudo-classes, for example "2n+1", "odd" or "3".
internal readonly struct CssPositionFormula
{
    private const string Odd = "odd";
    private const string Even = "even";

    // The number in front of the "n".
    public int Step { get; }

    public int Offset { get; }

    public CssPositionFormula(int step, int offset)
    {
        Step = step;
        Offset = offset;
    }

    // Leaves the stream after the last token of the formula. The result is false if the formula is
    // not valid.
    public static bool Read(CssTokenStream stream, out CssPositionFormula formula)
    {
        formula = default;
        if (stream.IsAtEnd || stream.Peek().BlockKind is not CssBlockKind.None)
        {
            return false;
        }

        var token = stream.Read();
        if (token.Kind is CssTokenKind.Number && token.IsInteger)
        {
            formula = new CssPositionFormula(0, ConvertToInteger(token.Number));
            return true;
        }

        if (token.Kind is CssTokenKind.Identifier && token.Text.Span.Equals(Odd, StringComparison.OrdinalIgnoreCase))
        {
            formula = new CssPositionFormula(2, 1);
            return true;
        }

        if (token.Kind is CssTokenKind.Identifier && token.Text.Span.Equals(Even, StringComparison.OrdinalIgnoreCase))
        {
            formula = new CssPositionFormula(2, 0);
            return true;
        }

        if (!ReadStep(stream, token, out var step, out var rest))
        {
            return false;
        }

        stream.SkipWhiteSpace();
        if (!ReadOffset(stream, rest, out var offset))
        {
            return false;
        }

        formula = new CssPositionFormula(step, offset);
        return true;
    }

    // Whether the formula has this position for any "n" that is zero or larger. The first position
    // is 1.
    public bool Matches(int position)
    {
        var distance = (long)position - Offset;
        return Step == 0
            ? distance == 0
            : distance % Step == 0 && distance / Step >= 0;
    }

    public void AppendTo(StringBuilder output)
    {
        switch (Step)
        {
            case 0:
                output.Append(CultureInfo.InvariantCulture, $"{Offset}");
                return;
            case 1:
                output.Append('n');
                break;
            case -1:
                output.Append("-n");
                break;
            default:
                output.Append(CultureInfo.InvariantCulture, $"{Step}n");
                break;
        }

        if (Offset != 0)
        {
            output.Append(CultureInfo.InvariantCulture, $"{Offset:+0;-0}");
        }
    }

    public override string ToString()
    {
        var output = new StringBuilder();
        AppendTo(output);
        return output.ToString();
    }

    // The tokenizer can join the "n" with what follows. The rest is then "n", "n-" or "n-123".
    private static bool ReadStep(CssTokenStream stream, CssToken token, out int step, out ReadOnlySpan<char> rest)
    {
        step = 1;
        rest = [];
        if (token.IsDelimiter('+') && stream.Peek().Kind is CssTokenKind.Identifier)
        {
            rest = stream.Read().Text.Span;
        }
        else if (token.Kind is CssTokenKind.Dimension && token.IsInteger)
        {
            step = ConvertToInteger(token.Number);
            rest = token.Text.Span;
        }
        else if (token.Kind is CssTokenKind.Identifier && token.Text.Span.StartsWith('-'))
        {
            step = -1;
            rest = token.Text.Span[1..];
        }
        else if (token.Kind is CssTokenKind.Identifier)
        {
            rest = token.Text.Span;
        }

        return rest is ['n' or 'N'] or ['n' or 'N', '-', ..];
    }

    private static bool ReadOffset(CssTokenStream stream, ReadOnlySpan<char> rest, out int offset)
    {
        offset = 0;
        if (rest.Length > 2)
        {
            return int.TryParse(rest[1..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out offset);
        }

        var sign = rest.Length == 1
            ? CssSign.None
            : CssSign.Minus;
        if (sign is CssSign.None && stream.Peek().Kind is CssTokenKind.Delimiter)
        {
            var character = stream.ReadAndSkipWhiteSpace().Delimiter;
            if (character is not ('+' or '-'))
            {
                return false;
            }

            sign = character is '+'
                ? CssSign.Plus
                : CssSign.Minus;
        }

        if (sign is CssSign.None && stream.Peek().Kind is not CssTokenKind.Number)
        {
            return true;
        }

        // The number has a sign of its own if there was none before, and only then.
        var number = stream.Peek();
        if (number.Kind is not CssTokenKind.Number || !number.IsInteger || (number.Sign is CssSign.None) == (sign is CssSign.None))
        {
            return false;
        }

        stream.Read();
        var value = ConvertToInteger(number.Number);
        offset = sign is CssSign.Minus
            ? -value
            : value;
        return true;
    }

    private static int ConvertToInteger(double number)
    {
        return (int)double.Clamp(number, int.MinValue, int.MaxValue);
    }
}
