// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Math;

// The function "random()".
internal sealed partial class CssMathParser
{
    private const string GeneratedPrefix = "ua-";

    private CssMathRandom? ReadRandom(State state)
    {
        var key = ReadRandomKey();
        if (key is not null && !_reader.SkipComma())
        {
            return null;
        }

        key ??= CreateRandomKey();
        if (ReadList(state, 2, 3) is not { } operands || !_reader.HasElement)
        {
            return null;
        }

        _reader.RandomCount++;
        var category = CssMathBuilder.FindCommonCategory(operands);
        if (category is CssMathCategory.Other)
        {
            return null;
        }

        var step = operands.Length > 2
            ? operands[2]
            : null;
        return new CssMathRandom(category, key, operands[0], operands[1], step);
    }

    // If the name is missing, each "random()" in a value is separate.
    private CssRandomKey CreateRandomKey()
    {
        return new CssRandomKey(null, true, $"{GeneratedPrefix}{_reader.ScopeName}-{_reader.RandomCount + 1}");
    }

    private CssRandomKey? ReadRandomKey()
    {
        if (_stream.Peek().Kind is not CssTokenKind.Identifier)
        {
            return null;
        }

        if (IsWord("fixed"))
        {
            return ReadFixedKey();
        }

        if (_reader.PeekKeyword() is CssValueKeyword.Auto)
        {
            _stream.ReadAndSkipWhiteSpace();
            return CreateRandomKey();
        }

        return ReadNamedKey();
    }

    private CssRandomKey? ReadFixedKey()
    {
        // The largest number that is less than 1, with the precision of "float".
        const double MaximumNumber = 1 - (1.0 / (1 << 24));
        var start = _stream.Position;
        _stream.ReadAndSkipWhiteSpace();
        var number = _reader.ReadNumber(CssNumberRange.All);
        if (number is null or CssNumericValue { Number: < 0 or > 1 })
        {
            _stream.Restore(start);
            return null;
        }

        return number is CssNumericValue { Number: 1 }
            ? new CssRandomKey(CssNumericValue.Create(MaximumNumber, CssUnit.Number))
            : new CssRandomKey(number);
    }

    // The parts can be in any order: a name, "element-scoped", and how the property matters.
    private CssRandomKey? ReadNamedKey()
    {
        string? name = null;
        string? generatedName = null;
        var isElementScoped = false;
        while (_stream.Peek().Kind is CssTokenKind.Identifier)
        {
            var text = _stream.Peek().Text.Span;
            if (name is null && text.StartsWith("--"))
            {
                name = text.ToString();
            }
            else if (!isElementScoped && IsWord("element-scoped"))
            {
                isElementScoped = true;
            }
            else if (generatedName is null && IsWord("property-scoped"))
            {
                generatedName = $"{GeneratedPrefix}{_reader.ScopeName}";
            }
            else if (generatedName is null && IsWord("property-index-scoped"))
            {
                generatedName = $"{GeneratedPrefix}{_reader.ScopeName}-{_reader.RandomCount + 1}";
            }
            else if (generatedName is null && text.StartsWith(GeneratedPrefix))
            {
                generatedName = text.ToString();
            }
            else
            {
                break;
            }

            _stream.ReadAndSkipWhiteSpace();
        }

        return name is null && generatedName is null && !isElementScoped
            ? null
            : new CssRandomKey(name, isElementScoped, generatedName);
    }

    // These words are not in the list of keywords, and Chromium compares their case.
    private bool IsWord(string text)
    {
        return _stream.Peek().Text.Span.SequenceEqual(text);
    }
}
