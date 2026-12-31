// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Conditions;
using HyperText.Css.Selectors;
using HyperText.Css.Syntax;

namespace HyperText.Css.Rules;

// Rules that contain other rules.
internal sealed partial class CssRuleParser
{
    private CssMediaRule? ReadMedia(int start, CssNestingKind nestingKind)
    {
        CssMediaQueryList queries;
        using (_stream.AddBoundary(CssTokenKind.LeftBrace))
        using (_stream.AddBoundary(CssTokenKind.Semicolon))
        {
            queries = CssMediaQueryList.Read(_stream, _context);
        }

        if (!IsAtBlock())
        {
            return null;
        }

        var rules = ReadGroupBlock(nestingKind);
        return new CssMediaRule(GetRange(start), queries, rules);
    }

    private CssSupportsRule? ReadSupports(int start, CssNestingKind nestingKind)
    {
        var conditionStart = _stream.NextStart;
        var parser = new CssSupportsParser(_stream, _context, _namespaces);
        if (parser.Read() is not { } isSupported)
        {
            SkipRule();
            return null;
        }

        var condition = GetConditionText(conditionStart, _stream.NextStart);
        if (!IsAtBlock())
        {
            return null;
        }

        var rules = ReadGroupBlock(nestingKind);
        return new CssSupportsRule(GetRange(start), condition, isSupported, rules);
    }

    // The text of the source with a single space instead of any other white space.
    private string GetConditionText(int start, int end)
    {
        var output = new StringBuilder();
        foreach (var character in _stream.GetText(start, end - start))
        {
            if (!CssCharacters.IsWhiteSpace(character))
            {
                output.Append(character);
            }
            else if (output is [.., not ' '])
            {
                output.Append(' ');
            }
        }

        return output.ToString().TrimEnd(' ');
    }

    private CssContainerRule? ReadContainer(int start, CssNestingKind nestingKind)
    {
        var queries = CssContainerQuery.ReadList(_stream, _context);
        if (queries.IsEmpty)
        {
            SkipRule();
            return null;
        }

        if (!IsAtBlock())
        {
            return null;
        }

        var rules = ReadGroupBlock(nestingKind);
        return new CssContainerRule(GetRange(start), queries, rules);
    }

    private CssStartingStyleRule? ReadStartingStyle(int start, CssNestingKind nestingKind)
    {
        if (!IsAtBlock())
        {
            return null;
        }

        var rules = ReadGroupBlock(nestingKind);
        return new CssStartingStyleRule(GetRange(start), rules);
    }

    private CssScopeRule? ReadScope(int start, CssNestingKind nestingKind)
    {
        var scopeStart = ReadScopeBoundary(nestingKind);
        CssSelectorList? scopeEnd = null;
        var position = _stream.Position;
        if (_values.SkipKeyword(CssValueKeyword.To))
        {
            scopeEnd = ReadScopeBoundary(CssNestingKind.Scope);
            if (scopeEnd is null)
            {
                _stream.Restore(position);
            }
        }

        if (!IsAtBlock())
        {
            return null;
        }

        var content = new BlockContent();
        using (_stream.EnterBlock())
        {
            ReadBlockContent(CssRuleKind.Scope, CssNestingKind.Scope, content, true);
        }

        return new CssScopeRule(GetRange(start), scopeStart, scopeEnd, content.Rules.DrainToImmutable());
    }

    private CssSelectorList? ReadScopeBoundary(CssNestingKind nestingKind)
    {
        if (_stream.Peek().Kind is not CssTokenKind.LeftParenthesis)
        {
            return null;
        }

        CssSelectorList? selectors;
        using (var block = _stream.EnterTentativeBlock())
        {
            selectors = CssSelectorParser.ReadScopeBoundary(_stream, _context, _namespaces, nestingKind);
            if (selectors is null || !block.Complete())
            {
                return null;
            }
        }

        _stream.SkipWhiteSpace();
        return selectors;
    }

    // Reads a layer with a block, or a list of layers with a semicolon.
    private CssRule? ReadLayer(int start, CssNestingKind nestingKind)
    {
        var names = ImmutableArray.CreateBuilder<string>();
        while (!_stream.IsAtEnd && _stream.Peek().Kind is not (CssTokenKind.LeftBrace or CssTokenKind.Semicolon))
        {
            if ((names.Count > 0 && !_values.SkipComma()) || ReadLayerName() is not { } name)
            {
                SkipRule();
                return null;
            }

            names.Add(name);
        }

        if (_stream.IsAtEnd || _stream.Peek().Kind is CssTokenKind.Semicolon)
        {
            if (names.Count == 0 || nestingKind is CssNestingKind.Rule)
            {
                SkipRule();
                return null;
            }

            return SkipEndOfRule()
                ? new CssLayerOrderRule(GetRange(start), names.DrainToImmutable())
                : null;
        }

        if (names.Count > 1)
        {
            SkipRule();
            return null;
        }

        var layer = names.Count == 0
            ? ""
            : names[0];
        var rules = ReadGroupBlock(nestingKind);
        return new CssLayerRule(GetRange(start), layer, rules);
    }

    // Reads identifiers with dots between them. White space is not possible inside. The result
    // contains escape sequences, so that it differs for "a.b" and "a\.b".
    private string? ReadLayerName()
    {
        if (_stream.Peek().Kind is not CssTokenKind.Identifier)
        {
            return null;
        }

        var name = new StringBuilder();
        CssTextFormat.AppendIdentifier(name, _stream.Read().Text.Span);
        while (_stream.Peek().IsDelimiter('.'))
        {
            var position = _stream.Position;
            _stream.Read();
            if (_stream.Peek().Kind is not CssTokenKind.Identifier)
            {
                _stream.Restore(position);
                break;
            }

            name.Append('.');
            CssTextFormat.AppendIdentifier(name, _stream.Read().Text.Span);
        }

        _stream.SkipWhiteSpace();
        return name.ToString();
    }
}
