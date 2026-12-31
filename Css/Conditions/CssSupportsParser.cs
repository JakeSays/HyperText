// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css.Properties;
using HyperText.Css.Rules;
using HyperText.Css.Selectors;
using HyperText.Css.Syntax;

namespace HyperText.Css.Conditions;

// Reads the condition of "@supports" and finds out whether it is true. The result is null if there
// is an error.
internal sealed class CssSupportsParser
{
    private readonly CssTokenStream _stream;
    private readonly CssParserContext _context;
    private readonly CssNamespaces _namespaces;
    private readonly CssValueReader _values;

    public CssSupportsParser(CssTokenStream stream, CssParserContext context, CssNamespaces namespaces)
    {
        _stream = stream;
        _context = context;
        _namespaces = namespaces;
        _values = new CssValueReader(stream, context, CssValueMode.Standard);
    }

    public bool? Read()
    {
        _stream.SkipWhiteSpace();
        return ReadCondition();
    }

    // Reads a declaration such as "display: grid". The result is true if the property has this
    // value.
    public bool ReadDeclaration()
    {
        if (_stream.Peek().Kind is not CssTokenKind.Identifier)
        {
            return false;
        }

        var parser = new CssDeclarationParser(_stream, _context);
        return parser.Read(CssRuleKind.Style, []);
    }

    private bool? ReadCondition()
    {
        if (SkipWord("not"))
        {
            return !ReadOperand();
        }

        var result = ReadOperand();
        if (IsWord("and"))
        {
            while (SkipWord("and"))
            {
                // An error in one part is an error of the whole condition.
                var operand = ReadOperand();
                result = result is null || operand is null
                    ? null
                    : result.Value && operand.Value;
            }
        }
        else if (IsWord("or"))
        {
            while (SkipWord("or"))
            {
                var operand = ReadOperand();
                result = result is null || operand is null
                    ? null
                    : result.Value || operand.Value;
            }
        }

        return result;
    }

    private bool? ReadOperand()
    {
        if (_stream.Peek().Kind is CssTokenKind.LeftParenthesis)
        {
            if (ReadBlock(() => ReadCondition() is true) || ReadBlock(ReadDeclaration))
            {
                return true;
            }
        }
        else if (_stream.Peek().Kind is not CssTokenKind.Function)
        {
            return null;
        }
        else if (ReadFunction())
        {
            return true;
        }

        // Anything else in parentheses is possible, but not supported.
        return ReadBlock(SkipAnything)
            ? false
            : null;
    }

    private bool ReadFunction()
    {
        return _values.PeekFunction() switch
        {
            CssValueKeyword.Selector => ReadBlock(() => CssSelectorParser.IsSupported(_stream, _context, _namespaces)),
            CssValueKeyword.FontFormat => ReadBlock(ReadFontFormat),
            CssValueKeyword.FontTech => ReadBlock(ReadFontTechnology),
            CssValueKeyword.AtRule => ReadBlock(ReadRuleName),
            CssValueKeyword.NamedFeature => ReadBlock(ReadNamedFeature),
            _ => false,
        };
    }

    // Reads the content of parentheses or a function. If the result is false, the stream is at the
    // start again.
    private bool ReadBlock(Func<bool> read)
    {
        using (var block = _stream.EnterTentativeBlock())
        {
            _stream.SkipWhiteSpace();
            if (!read() || !block.Complete())
            {
                return false;
            }
        }

        _stream.SkipWhiteSpace();
        return true;
    }

    private bool SkipAnything()
    {
        return CssConditionParser.SkipAnyValue(_stream);
    }

    private bool ReadFontFormat()
    {
        return _values.ReadKeyword(
            CssValueKeyword.Collection,
            CssValueKeyword.Opentype,
            CssValueKeyword.Truetype,
            CssValueKeyword.Woff,
            CssValueKeyword.Woff2) is not null;
    }

    private bool ReadFontTechnology()
    {
        return _values.ReadKeyword(
            CssValueKeyword.FeaturesOpentype,
            CssValueKeyword.FeaturesAat,
            CssValueKeyword.ColorColrv0,
            CssValueKeyword.ColorColrv1,
            CssValueKeyword.ColorSbix,
            CssValueKeyword.ColorCbdt,
            CssValueKeyword.Variations,
            CssValueKeyword.Palettes) is not null;
    }

    // The text "@charset" is valid in every browser, but not a rule.
    private bool ReadRuleName()
    {
        return _stream.Peek().Kind is CssTokenKind.AtKeyword
            && CssRuleKinds.Find(_stream.ReadAndSkipWhiteSpace().Text.Span) is not (null or CssRuleKind.Charset);
    }

    private bool ReadNamedFeature()
    {
        return _values.ReadKeyword(
            CssValueKeyword.AnchorPositionFollowsTransforms,
            CssValueKeyword.SingleAxisScrollContainer) is not null;
    }

    private bool SkipWord(string word)
    {
        if (!IsWord(word))
        {
            return false;
        }

        _stream.ReadAndSkipWhiteSpace();
        return true;
    }

    private bool IsWord(string word)
    {
        ref readonly var token = ref _stream.Peek();
        return token.Kind is CssTokenKind.Identifier && token.Text.Span.Equals(word, StringComparison.OrdinalIgnoreCase);
    }
}
