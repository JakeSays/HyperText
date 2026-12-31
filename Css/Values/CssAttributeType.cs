// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// How the function "attr()" reads the text of an attribute.
internal sealed class CssAttributeType
{
    // The text itself, which is also the default.
    public static readonly CssAttributeType Text = new(null, null);

    // The unit for the number in the attribute. An unknown unit makes the value invalid later.
    public CssUnit? Unit { get; }

    public CssSyntax? Syntax { get; }

    private CssAttributeType(CssUnit? unit, CssSyntax? syntax)
    {
        Unit = unit;
        Syntax = syntax;
    }

    // Chromium skips the white space after some of the types only.
    public static CssAttributeType? Read(CssTokenStream stream)
    {
        ref readonly var token = ref stream.Peek();
        if (token.IsDelimiter('%'))
        {
            stream.Read();
            return new CssAttributeType(CssUnit.Percentage, null);
        }

        if (token.Kind is CssTokenKind.Identifier)
        {
            return ReadName(stream);
        }

        return token.Kind is CssTokenKind.Function && token.Text.Span.Equals("type", StringComparison.OrdinalIgnoreCase)
            ? ReadSyntax(stream)
            : null;
    }

    private static CssAttributeType ReadName(CssTokenStream stream)
    {
        var name = stream.Read().Text.Span;
        switch (name)
        {
            case "raw-string":
                return Text;
            case "number":
                return new CssAttributeType(CssUnit.Number, null);
            default:
                stream.SkipWhiteSpace();
                var unit = CssUnits.Find(name);
                var isValid = CssUnits.IsLength(unit) || unit is (>= CssUnit.Degree and <= CssUnit.Kilohertz) or CssUnit.Fraction;
                return isValid
                    ? new CssAttributeType(unit, null)
                    : new CssAttributeType(CssUnit.Unknown, null);
        }
    }

    // A URI must not come from an attribute, because it would send the content of the page to a
    // server.
    private static CssAttributeType? ReadSyntax(CssTokenStream stream)
    {
        CssSyntax? syntax;
        using (var block = stream.EnterTentativeBlock())
        {
            stream.SkipWhiteSpace();
            syntax = CssSyntax.Read(stream);
            if (syntax is null || syntax.Contains(CssSyntaxType.Url) || !block.Complete())
            {
                return null;
            }
        }

        stream.SkipWhiteSpace();
        return new CssAttributeType(null, syntax);
    }
}
