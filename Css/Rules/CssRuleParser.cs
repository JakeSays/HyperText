// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;

namespace HyperText.Css.Rules;

// Reads style sheets. An error only affects the rule or the declaration that contains it, and the
// parser continues after that.
//
// The other files contain the content of blocks ("Blocks"), rules that contain other rules
// ("Groups") and all other rules ("Definitions").
internal sealed partial class CssRuleParser
{
    // The rules that are possible at certain places. Each kind has one bit.
    private static readonly ulong ConditionalRules = GetFlags(CssRuleKind.Media, CssRuleKind.Supports, CssRuleKind.Container);

    private static readonly ulong NestedRules = ConditionalRules
        | GetFlags(CssRuleKind.Layer, CssRuleKind.Scope, CssRuleKind.StartingStyle, CssRuleKind.ViewTransition);

    private static readonly ulong RegularRules = NestedRules | GetFlags(
        CssRuleKind.Style,
        CssRuleKind.FontFace,
        CssRuleKind.FontPaletteValues,
        CssRuleKind.FontFeatureValues,
        CssRuleKind.Keyframes,
        CssRuleKind.Page,
        CssRuleKind.PositionTry,
        CssRuleKind.Property,
        CssRuleKind.CounterStyle,
        CssRuleKind.Function);

    private static readonly ulong TopLevelRules = RegularRules | GetFlags(CssRuleKind.Import, CssRuleKind.Namespace);

    private readonly string _text;
    private readonly CssTokenStream _stream;
    private readonly CssParserContext _context;
    private readonly CssNamespaces _namespaces;
    private readonly CssDeclarationParser _declarations;
    private readonly CssDescriptorParser _descriptors;
    private readonly CssValueReader _values;

    // Receives all declarations with their places, in the order of the text, or null if nobody
    // needs them
    private readonly List<CssDeclarationSource>? _sources;

    // The namespaces are those that the text can already use. A rule "@namespace" in the text adds
    // another one to them.
    public CssRuleParser(string text, CssParserContext context, List<CssDeclarationSource>? sources = null, CssNamespaces? namespaces = null)
    {
        _sources = sources;
        _namespaces = namespaces ?? new CssNamespaces();
        _text = text;
        _stream = new CssTokenStream(text, 0, context.Options, []);
        _context = context;
        _declarations = new CssDeclarationParser(_stream, context);
        _descriptors = new CssDescriptorParser(_stream, context);
        _values = new CssValueReader(_stream, context, CssValueMode.Descriptor);
    }

    public CssStyleSheet ReadStyleSheet()
    {
        // Old pages have "<!--" and "-->" around the text of a "<style>" element.
        var rules = ReadRules(TopLevelRules, CssNestingKind.None, true);
        return new CssStyleSheet(rules, _namespaces, _text, _context.BaseUri);
    }

    // Reads the text of the attribute "style".
    public ImmutableArray<CssDeclaration> ReadInlineStyle()
    {
        var content = new BlockContent();
        ReadBlockContent(CssRuleKind.Style, CssNestingKind.None, content);
        return content.CombineDeclarations(_context.IsQuirksMode);
    }

    // Reads declarations as if they were in the block of a rule. Only their places matter here.
    public void ReadDeclarations(CssRuleKind kind)
    {
        ReadBlockContent(kind, CssNestingKind.None, new BlockContent());
    }

    private static ulong GetFlags(params ReadOnlySpan<CssRuleKind> kinds)
    {
        var flags = 0UL;
        foreach (var kind in kinds)
        {
            flags |= 1UL << (int)kind;
        }

        return flags;
    }

    private ImmutableArray<CssRule> ReadRules(ulong allowedRules, CssNestingKind nestingKind, bool allowsComments = false)
    {
        var rules = ImmutableArray.CreateBuilder<CssRule>();
        var hasSeenImport = false;
        while (!_stream.IsAtEnd)
        {
            var kind = _stream.Peek().Kind;
            if (kind is CssTokenKind.WhiteSpace || (allowsComments && kind is CssTokenKind.CommentOpen or CssTokenKind.CommentClose))
            {
                _stream.Read();
                continue;
            }

            var rule = kind is CssTokenKind.AtKeyword
                ? ReadAtRule(allowedRules, nestingKind)
                : ReadQualifiedRule(allowedRules, nestingKind);
            if (rule is null)
            {
                continue;
            }

            rules.Add(rule);
            allowedRules = RestrictOrder(allowedRules, rule, ref hasSeenImport);
        }

        return rules.DrainToImmutable();
    }

    // The rule "@import" must be at the start, then "@namespace", and then all others. Only the
    // order of layers can be defined before that.
    private static ulong RestrictOrder(ulong allowedRules, CssRule rule, ref bool hasSeenImport)
    {
        switch (rule)
        {
            case CssLayerOrderRule when !hasSeenImport:
                return allowedRules;
            case CssImportRule:
                hasSeenImport = true;
                return allowedRules;
            case CssNamespaceRule:
                hasSeenImport = true;
                return allowedRules & ~GetFlags(CssRuleKind.Import);
            default:
                return allowedRules & ~GetFlags(CssRuleKind.Import, CssRuleKind.Namespace);
        }
    }

    private CssRule? ReadAtRule(ulong allowedRules, CssNestingKind nestingKind)
    {
        var start = _stream.NextStart;
        var name = _stream.ReadAndSkipWhiteSpace().Text;
        if (CssRuleKinds.Find(name.Span) is not { } kind || (allowedRules & GetFlags(kind)) == 0)
        {
            SkipRule();
            return null;
        }

        switch (kind)
        {
            case CssRuleKind.Import:
                return ReadImport(start);
            case CssRuleKind.Namespace:
                return ReadNamespace(start);
            case CssRuleKind.Media:
                return ReadMedia(start, nestingKind);
            case CssRuleKind.Supports:
                return ReadSupports(start, nestingKind);
            case CssRuleKind.Container:
                return ReadContainer(start, nestingKind);
            case CssRuleKind.StartingStyle:
                return ReadStartingStyle(start, nestingKind);
            case CssRuleKind.Scope:
                return ReadScope(start, nestingKind);
            case CssRuleKind.Layer:
                return ReadLayer(start, nestingKind);
            case CssRuleKind.Keyframes:
                return ReadKeyframes(start, name.Span.StartsWith('-'));
            case CssRuleKind.Page:
                return ReadPage(start);
            case CssRuleKind.PageMargin:
                return ReadPageMargin(start, name.ToString());
            case CssRuleKind.FontFace:
            case CssRuleKind.ViewTransition:
                return ReadDescriptors(start, kind, "");
            case CssRuleKind.FontPaletteValues:
                return ReadFontPaletteValues(start);
            case CssRuleKind.CounterStyle:
                return ReadCounterStyle(start);
            case CssRuleKind.FontFeatureValues:
                return ReadFontFeatureValues(start);
            case CssRuleKind.Property:
                return ReadCustomProperty(start);
            case CssRuleKind.PositionTry:
                return ReadPositionTry(start);
            case CssRuleKind.Function:
                return ReadFunction(start);
            default:
                throw new InvalidOperationException("The rule does not have a name after \"@\".");
        }
    }

    // A rule that starts with a selector, or a step of an animation.
    private CssRule? ReadQualifiedRule(ulong allowedRules, CssNestingKind nestingKind)
    {
        if ((allowedRules & GetFlags(CssRuleKind.Style)) != 0)
        {
            return ReadStyleRule(nestingKind, false, out _);
        }

        if ((allowedRules & GetFlags(CssRuleKind.Keyframe)) != 0)
        {
            return ReadKeyframe();
        }

        _stream.SkipUntil(CssTokenKind.LeftBrace);
        SkipBlock();
        return null;
    }

    // Skips a rule with an error, up to the end of its block or up to the semicolon.
    private void SkipRule()
    {
        _stream.SkipUntil(CssTokenKind.LeftBrace, CssTokenKind.Semicolon);
        if (_stream.IsAtEnd)
        {
            return;
        }

        if (_stream.Peek().Kind is CssTokenKind.Semicolon)
        {
            _stream.Read();
        }
        else
        {
            SkipBlock();
        }
    }

    private void SkipBlock()
    {
        if (_stream.Peek().Kind is CssTokenKind.LeftBrace)
        {
            _stream.EnterBlock().Dispose();
        }
    }

    // Whether the block of a rule follows. If something else is there, the whole rule is skipped.
    private bool IsAtBlock()
    {
        _stream.SkipWhiteSpace();
        if (_stream.IsAtEnd)
        {
            return false;
        }

        if (_stream.Peek().Kind is CssTokenKind.LeftBrace)
        {
            return true;
        }

        SkipRule();
        return false;
    }

    // Skips the semicolon after a rule that does not have a block. If something else is there, the
    // whole rule is skipped.
    private bool SkipEndOfRule()
    {
        _stream.SkipWhiteSpace();
        if (_stream.IsAtEnd)
        {
            return true;
        }

        if (_stream.Peek().Kind is CssTokenKind.Semicolon)
        {
            _stream.Read();
            return true;
        }

        SkipRule();
        return false;
    }

    private CssSourceRange GetRange(int start)
    {
        return new CssSourceRange(start, _stream.Position);
    }

    private sealed class BlockContent
    {
        public List<CssDeclaration> Declarations { get; } = [];

        public List<CssDescriptorValue> Descriptors { get; } = [];

        public ImmutableArray<CssRule>.Builder Rules { get; } = ImmutableArray.CreateBuilder<CssRule>();

        public ImmutableArray<CssDeclaration> CombineDeclarations(bool isQuirksMode)
        {
            return CssDeclarationFilter.Combine(Declarations, 0, isQuirksMode);
        }
    }
}
