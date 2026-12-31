// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Css.Properties;
using HyperText.Css.Selectors;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Rules;

// The content of blocks: declarations and nested rules in any order.
internal sealed partial class CssRuleParser
{
    // Whether one of the rules around the current block has a selector.
    private bool _isInStyleRule;

    // A nested rule ends at a semicolon after an error, because the text could be a broken
    // declaration.
    private CssStyleRule? ReadStyleRule(CssNestingKind nestingKind, bool isNested, out bool hasInvalidSelector)
    {
        hasInvalidSelector = false;
        var start = _stream.NextStart;

        // The text "--name: value" always counts as a declaration, even where only rules are
        // possible.
        var isCustomProperty = StartsCustomProperty();
        var selectors = CssSelectorParser.ReadPrelude(_stream, _context, _namespaces, nestingKind, isNested);
        if (selectors is null)
        {
            if (isNested)
            {
                _stream.SkipUntil(CssTokenKind.LeftBrace, CssTokenKind.Semicolon);
            }
            else
            {
                _stream.SkipUntil(CssTokenKind.LeftBrace);
            }
        }

        if (_stream.Peek().Kind is not CssTokenKind.LeftBrace || (isCustomProperty && isNested))
        {
            // The caller skips the rest.
            return null;
        }

        if (selectors is null || isCustomProperty)
        {
            SkipBlock();
            hasInvalidSelector = !isCustomProperty;
            return null;
        }

        var content = new BlockContent();
        using (_stream.EnterBlock())
        {
            ReadBlockContent(CssRuleKind.Style, CssNestingKind.Rule, content);
        }

        return new CssStyleRule(
            GetRange(start),
            selectors,
            content.CombineDeclarations(_context.IsQuirksMode),
            content.Rules.DrainToImmutable());
    }

    private bool StartsCustomProperty()
    {
        if (_stream.Peek().Kind is not CssTokenKind.Identifier || !CssIdentifierRules.IsCustomProperty(_stream.Peek().Text.Span))
        {
            return false;
        }

        var start = _stream.Position;
        _stream.ReadAndSkipWhiteSpace();
        var isDeclaration = _stream.Peek().Kind is CssTokenKind.Colon;
        _stream.Restore(start);
        return isDeclaration;
    }

    // Reads up to the end of the block. Declarations after a nested rule become a rule of their
    // own. In a block that cannot have declarations itself, such as that of "@media", this also
    // applies to the first ones.
    private void ReadBlockContent(CssRuleKind kind, CssNestingKind nestingKind, BlockContent content, bool wrapsDeclarations = false)
    {
        var allowsSelectors = nestingKind is CssNestingKind.Rule or CssNestingKind.Scope;
        var wrappedStart = wrapsDeclarations
            ? 0
            : int.MaxValue;
        var textStart = _stream.Position;
        while (!_stream.IsAtEnd)
        {
            var tokenKind = _stream.Peek().Kind;
            if (tokenKind is CssTokenKind.WhiteSpace or CssTokenKind.Semicolon)
            {
                _stream.Read();
                continue;
            }

            CssRule? rule = null;
            var ruleStart = _stream.Position;
            if (tokenKind is CssTokenKind.AtKeyword)
            {
                rule = ReadNestedAtRule(kind, nestingKind);
                if (rule is null)
                {
                    continue;
                }
            }
            else if (tokenKind is CssTokenKind.Identifier && ReadDeclaration(kind, content))
            {
                continue;
            }
            else if (tokenKind is not CssTokenKind.Function && allowsSelectors)
            {
                rule = ReadNestedStyleRule(kind, nestingKind, out var hasInvalidSelector);
                if (hasInvalidSelector)
                {
                    continue;
                }
            }

            if (rule is null)
            {
                SkipDeclaration();
                continue;
            }

            WrapDeclarations(kind, nestingKind, content, wrappedStart, new CssSourceRange(textStart, ruleStart));
            wrappedStart = GetDeclarationCount(kind, content);
            content.Rules.Add(rule);
            textStart = _stream.Position;
        }

        WrapDeclarations(kind, nestingKind, content, wrappedStart, GetRange(textStart));
    }

    // Also skips the semicolon. If the result is false, the text can be a nested rule.
    private bool ReadDeclaration(CssRuleKind kind, BlockContent content)
    {
        var start = _stream.Position;
        var textStart = _stream.NextStart;
        var count = content.Declarations.Count;
        bool isRead;
        using (_stream.AddBoundary(CssTokenKind.Semicolon))
        {
            isRead = CssRuleKinds.HasDescriptors(kind)
                ? _descriptors.Read(kind, content.Descriptors)
                : _declarations.Read(kind, content.Declarations);
        }

        if (isRead)
        {
            AddSource(kind, content, count, GetRange(textStart));
        }

        if (_stream.Peek().Kind is CssTokenKind.Semicolon)
        {
            // Whatever this was, a rule does not contain a semicolon outside of its block.
            _stream.Read();
            return true;
        }

        if (!isRead)
        {
            _stream.Restore(start);
        }

        return isRead;
    }

    // The declarations from this index on are the result of a single one in the text.
    private void AddSource(CssRuleKind kind, BlockContent content, int start, CssSourceRange range)
    {
        if (_sources is null)
        {
            return;
        }

        if (CssRuleKinds.HasDescriptors(kind))
        {
            var descriptor = content.Descriptors[^1];
            var name = descriptor.CustomName ?? CssCharacters.ToLowercase(new CssTokenizer(_text, range.Start).ReadToken().Text.ToString());
            _sources.Add(new CssDeclarationSource(range, name, descriptor.Value));
        }
        else if (content.Declarations.Count > start)
        {
            _sources.Add(new CssDeclarationSource(range, [.. content.Declarations[start..]]));
        }
    }

    private void SkipDeclaration()
    {
        _stream.SkipUntil(CssTokenKind.Semicolon);
        if (!_stream.IsAtEnd)
        {
            _stream.Read();
        }
    }

    private CssStyleRule? ReadNestedStyleRule(CssRuleKind parentKind, CssNestingKind nestingKind, out bool hasInvalidSelector)
    {
        var wasInStyleRule = _isInStyleRule;
        _isInStyleRule |= parentKind is CssRuleKind.Style;
        var rule = ReadStyleRule(nestingKind, true, out hasInvalidSelector);
        _isInStyleRule = wasInStyleRule;
        return rule;
    }

    private CssRule? ReadNestedAtRule(CssRuleKind parentKind, CssNestingKind nestingKind)
    {
        var wasInStyleRule = _isInStyleRule;
        _isInStyleRule |= parentKind is CssRuleKind.Style;
        var allowedRules = parentKind switch
        {
            CssRuleKind.Scope when !_isInStyleRule => RegularRules,
            CssRuleKind.Scope or CssRuleKind.Style => NestedRules,
            CssRuleKind.Page => GetFlags(CssRuleKind.PageMargin),
            CssRuleKind.Function => ConditionalRules,
            _ => 0UL,
        };
        var rule = ReadAtRule(allowedRules, nestingKind);
        _isInStyleRule = wasInStyleRule;
        return rule;
    }

    private static int GetDeclarationCount(CssRuleKind kind, BlockContent content)
    {
        return CssRuleKinds.HasDescriptors(kind)
            ? content.Descriptors.Count
            : content.Declarations.Count;
    }

    // Moves the declarations from this index on into a rule. In "@page", they stay with the others.
    private void WrapDeclarations(CssRuleKind kind, CssNestingKind nestingKind, BlockContent content, int start, CssSourceRange range)
    {
        var count = GetDeclarationCount(kind, content);
        if (kind is CssRuleKind.Page || start >= count)
        {
            return;
        }

        if (CssRuleKinds.HasDescriptors(kind))
        {
            content.Rules.Add(new CssFunctionDeclarations(range, [.. content.Descriptors[start..]]));
            content.Descriptors.RemoveRange(start, count - start);
            return;
        }

        var declarations = CssDeclarationFilter.Combine(content.Declarations, start, _context.IsQuirksMode);
        content.Rules.Add(new CssNestedDeclarations(range, nestingKind is CssNestingKind.Scope, declarations));
        content.Declarations.RemoveRange(start, count - start);
    }

    // Reads the block of a rule such as "@media". Inside of a rule with a selector, it can also
    // contain declarations.
    private ImmutableArray<CssRule> ReadGroupBlock(CssNestingKind nestingKind)
    {
        using var block = _stream.EnterBlock();
        if (nestingKind is CssNestingKind.None or CssNestingKind.Scope)
        {
            return ReadRules(RegularRules, nestingKind);
        }

        var content = new BlockContent();
        var kind = nestingKind is CssNestingKind.Function
            ? CssRuleKind.Function
            : CssRuleKind.Style;
        ReadBlockContent(kind, nestingKind, content, true);
        return content.Rules.DrainToImmutable();
    }

    // Reads the block of a rule that only contains declarations.
    private ImmutableArray<CssDeclaration> ReadDeclarationBlock(CssRuleKind kind)
    {
        var content = new BlockContent();
        using (_stream.EnterBlock())
        {
            ReadBlockContent(kind, CssNestingKind.None, content);
        }

        return content.CombineDeclarations(_context.IsQuirksMode);
    }
}
