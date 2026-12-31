// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;

namespace HyperText.Css.Selectors;

// Reads selectors. The files "CssSelectorParser.Compounds.cs" and "CssSelectorParser.Pseudo.cs"
// contain the smaller parts.
internal sealed partial class CssSelectorParser
{
    private readonly CssTokenStream _stream;
    private readonly bool _isHtmlDocument;

    // Whether this is a default style sheet, which can also use some states that only exist for it.
    private readonly bool _isBuiltIn;
    private readonly CssNamespaces _namespaces;

    // In a test of "@supports", an unknown part inside of ":is()" makes the whole selector
    // unsupported.
    private readonly bool _isSupportTest;

    // Set by an error that cannot be a missing part. It applies to the whole list, except inside of
    // ":is()" and ":where()".
    private bool _hasFailed;

    // The place after the last compound. White space and comments can follow.
    private int _compoundEnd;

    private CssSelectorParserState _state;

    private CssSelectorParser(CssTokenStream stream, CssParserContext context, CssNamespaces namespaces, bool isSupportTest)
    {
        _stream = stream;
        _isHtmlDocument = context.IsHtmlDocument;
        _isBuiltIn = context.ValueMode is CssValueMode.BuiltIn;
        _namespaces = namespaces;
        _isSupportTest = isSupportTest;
    }

    // For a text that consists only of selectors. The result is null if there is an error anywhere.
    public static CssSelectorList? Parse(string text, CssParserContext context, CssNamespaces namespaces, CssNestingKind nestingKind = CssNestingKind.None)
    {
        var stream = new CssTokenStream(text, 0, context.Options, []);
        var parser = new CssSelectorParser(stream, context, namespaces, false);
        stream.SkipWhiteSpace();
        var selectors = parser.ReadList(nestingKind);
        return stream.IsAtEnd
            ? selectors
            : null;
    }

    // Reads the selectors in front of the block of a rule. After an error, the stream is at the
    // next comma or at the block. The caller skips the rest.
    //
    // Inside of another rule, text such as "//color: red;" is not a declaration, so it becomes a
    // selector. It then has to end at the semicolon. Outside of rules, a semicolon does not end it,
    // because old pages depend on that.
    public static CssSelectorList? ReadPrelude(CssTokenStream stream, CssParserContext context, CssNamespaces namespaces, CssNestingKind nestingKind, bool endsAtSemicolon)
    {
        var parser = new CssSelectorParser(stream, context, namespaces, false);
        stream.SkipWhiteSpace();
        var selectors = ImmutableArray.CreateBuilder<CssSelector>(1);
        while (true)
        {
            var selector = parser.ReadSelector(nestingKind);
            if (selector is null || parser._hasFailed || !parser.IsAtEndOfSelector())
            {
                if (endsAtSemicolon && nestingKind is not CssNestingKind.None)
                {
                    stream.SkipUntil(CssTokenKind.LeftBrace, CssTokenKind.Comma, CssTokenKind.Semicolon);
                }
                else
                {
                    stream.SkipUntil(CssTokenKind.LeftBrace, CssTokenKind.Comma);
                }

                return null;
            }

            selectors.Add(selector);
            if (!parser.ReadComma())
            {
                return new CssSelectorList(selectors.DrainToImmutable());
            }
        }
    }

    // Reads the start or the end of an "@scope". The result is null if there is an error.
    public static CssSelectorList? ReadScopeBoundary(CssTokenStream stream, CssParserContext context, CssNamespaces namespaces, CssNestingKind nestingKind)
    {
        var parser = new CssSelectorParser(stream, context, namespaces, false);
        parser._state.DisallowsPseudoElements = true;
        stream.SkipWhiteSpace();
        var selectors = parser.ReadList(nestingKind);
        return stream.IsAtEnd
            ? selectors
            : null;
    }

    // Whether the rest of the block is a single selector that browsers know, for "@supports
    // selector()".
    public static bool IsSupported(CssTokenStream stream, CssParserContext context, CssNamespaces namespaces)
    {
        var parser = new CssSelectorParser(stream, context, namespaces, true);
        stream.SkipWhiteSpace();
        var selector = parser.ReadSelector(CssNestingKind.None);
        return selector is not null && !parser._hasFailed && stream.IsAtEnd && !HasUnknownInnerElement(selector);
    }

    // Every name with "-webkit-" is valid in a selector, but only some of them stand for something.
    private static bool HasUnknownInnerElement(CssSelector selector)
    {
        foreach (var compound in selector.Compounds)
        {
            foreach (var part in compound.Selectors)
            {
                if (part is CssPseudoElementSelector { PseudoElement: CssPseudoElement.InnerElement } innerElement && !CssPseudoElements.IsKnownInnerElement(innerElement.Name))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool IsAtEndOfSelector()
    {
        return _stream.IsAtEnd || _stream.Peek().Kind is CssTokenKind.LeftBrace or CssTokenKind.Comma;
    }

    // Also skips the white space after the comma.
    private bool ReadComma()
    {
        if (_stream.IsAtEnd || _stream.Peek().Kind is not CssTokenKind.Comma)
        {
            return false;
        }

        _stream.ReadAndSkipWhiteSpace();
        return true;
    }

    // Reads selectors as long as commas follow. The result is null if one of them has an error.
    private CssSelectorList? ReadList(CssNestingKind nestingKind)
    {
        var selectors = ImmutableArray.CreateBuilder<CssSelector>(1);
        do
        {
            if (ReadSelector(nestingKind) is not { } selector)
            {
                return null;
            }

            selectors.Add(selector);
        }
        while (ReadComma());

        return _hasFailed
            ? null
            : new CssSelectorList(selectors.DrainToImmutable());
    }

    // For the arguments of pseudo-classes. Inside of ":host()" and a few others, there can be only
    // compounds.
    private CssSelectorList? ReadArgumentList()
    {
        return _state.AllowsOnlyCompounds
            ? ReadCompoundList()
            : ReadList(CssNestingKind.None);
    }

    private CssSelectorList? ReadCompoundList()
    {
        var selectors = ImmutableArray.CreateBuilder<CssSelector>(1);
        do
        {
            if (ReadSingleCompound() is not { } selector)
            {
                return null;
            }

            selectors.Add(selector);
        }
        while (ReadComma());

        return _hasFailed
            ? null
            : new CssSelectorList(selectors.DrainToImmutable());
    }

    private CssSelector? ReadSingleCompound()
    {
        var start = _stream.NextStart;
        var compounds = ImmutableArray.CreateBuilder<CssCompoundSelector>(1);
        if (!ReadCompound(CssCombinator.None, compounds))
        {
            return null;
        }

        _stream.SkipWhiteSpace();
        return CreateSelector(compounds, start);
    }

    // Reads the argument of ":is()" and ":where()". An entry with an error is left out, and the
    // others still count.
    private CssSelectorList? ReadForgivingList()
    {
        if (_isSupportTest)
        {
            return ReadArgumentList();
        }

        var selectors = ImmutableArray.CreateBuilder<CssSelector>(1);
        while (!_stream.IsAtEnd)
        {
            if (ReadForgivingEntry() is { } selector)
            {
                selectors.Add(selector);
            }

            if (_stream.Peek().Kind is not CssTokenKind.Comma)
            {
                break;
            }

            _stream.ReadAndSkipWhiteSpace();
        }

        return new CssSelectorList(selectors.DrainToImmutable());
    }

    private CssSelector? ReadForgivingEntry()
    {
        var hadFailed = _hasFailed;
        _hasFailed = false;
        var start = _stream.Position;
        var selector = _state.AllowsOnlyCompounds
            ? ReadSingleCompound()
            : ReadSelector(CssNestingKind.None);
        var isValid = selector is not null && !_hasFailed && IsAtEndOfSelector();
        _hasFailed = hadFailed;
        if (isValid)
        {
            return selector;
        }

        if (_state.AllowsOnlyCompounds)
        {
            _stream.SkipUntil(CssTokenKind.Comma);
            return null;
        }

        _stream.Restore(start);
        return ReadInvalidEntry();
    }

    // Skips an entry with an error. If the entry refers to the parent rule, the selector as a whole
    // still does too.
    private CssSelector? ReadInvalidEntry()
    {
        var start = _stream.NextStart;
        var nestingKind = FindNestingKind(_stream);
        var end = _stream.NextStart;
        if (nestingKind is CssNestingKind.None)
        {
            return null;
        }

        var text = CssCharacters.TrimWhiteSpace(_stream.GetText(start, end - start)).ToString();
        var compound = new CssCompoundSelector([new CssInvalidSelector(text, nestingKind)], CssCombinator.None);
        return new CssSelector([compound], new CssSourceRange(start, start + text.Length));
    }

    // Skips tokens until a comma, and searches them for "&" and ":scope".
    private static CssNestingKind FindNestingKind(CssTokenStream stream)
    {
        var nestingKind = CssNestingKind.None;
        var isAfterColon = false;
        while (!stream.IsAtEnd)
        {
            var token = stream.Peek();
            if (token.BlockKind is CssBlockKind.Start)
            {
                var blockKind = FindNestingKindInBlock(stream);
                nestingKind = GetLarger(nestingKind, blockKind);
                continue;
            }

            if (token.Kind is CssTokenKind.Comma)
            {
                break;
            }

            if (token.IsDelimiter('&'))
            {
                nestingKind = CssNestingKind.Rule;
            }
            else if (isAfterColon && token.Kind is CssTokenKind.Identifier && token.Text.Span.Equals(ScopeName, StringComparison.OrdinalIgnoreCase))
            {
                nestingKind = CssNestingKind.Scope;
            }

            isAfterColon = token.Kind is CssTokenKind.Colon;
            stream.Read();
        }

        return nestingKind;
    }

    private static CssNestingKind FindNestingKindInBlock(CssTokenStream stream)
    {
        var nestingKind = CssNestingKind.None;
        using (stream.EnterBlock())
        {
            while (!stream.IsAtEnd)
            {
                nestingKind = GetLarger(nestingKind, FindNestingKind(stream));
                if (!stream.IsAtEnd)
                {
                    stream.Read();
                }
            }
        }

        return nestingKind;
    }

    private static CssNestingKind GetLarger(CssNestingKind left, CssNestingKind right)
    {
        return left > right
            ? left
            : right;
    }

    // Reads the argument of ":has()", where each selector relates to the element itself.
    private CssSelectorList? ReadRelativeList()
    {
        var selectors = ImmutableArray.CreateBuilder<CssSelector>(1);
        do
        {
            if (ReadRelativeSelector() is not { } selector)
            {
                return null;
            }

            selectors.Add(selector);
        }
        while (ReadComma());

        return _hasFailed || _state.AllowsOnlyCompounds || _state.PrecedingPseudoElement is not null
            ? null
            : new CssSelectorList(selectors.DrainToImmutable());
    }

    private CssSelector? ReadRelativeSelector()
    {
        var start = _stream.NextStart;
        var combinator = ReadCombinator();
        var firstCombinator = combinator is CssCombinator.None
            ? CssCombinator.Descendant
            : combinator;
        var compounds = ImmutableArray.CreateBuilder<CssCompoundSelector>();
        return ReadCompound(firstCombinator, compounds) && ReadOtherCompounds(compounds)
            ? CreateSelector(compounds, start)
            : null;
    }

    // A selector in a nested rule always relates to the parent. If it does not say so itself, the
    // parser adds "&" at the start, or ":scope" inside of "@scope".
    private CssSelector? ReadSelector(CssNestingKind nestingKind)
    {
        if (nestingKind is not CssNestingKind.None)
        {
            _stream.SkipWhiteSpace();
        }

        var start = _stream.NextStart;
        var compounds = ImmutableArray.CreateBuilder<CssCompoundSelector>(1);
        if (nestingKind is not CssNestingKind.None && IsCombinatorNext())
        {
            compounds.Add(CreateAnchor(nestingKind));
            return ReadCompound(ReadCombinator(), compounds) && ReadOtherCompounds(compounds)
                ? CreateSelector(compounds, start)
                : null;
        }

        if (!ReadCompound(CssCombinator.None, compounds) || !ReadOtherCompounds(compounds))
        {
            return null;
        }

        if (FindNestingKind(compounds) < nestingKind)
        {
            compounds[0] = compounds[0].ChangeCombinator(CssCombinator.Descendant);
            compounds.Insert(0, CreateAnchor(nestingKind));
        }

        return CreateSelector(compounds, start);
    }

    private static CssNestingKind FindNestingKind(ImmutableArray<CssCompoundSelector>.Builder compounds)
    {
        var nestingKind = CssNestingKind.None;
        foreach (var compound in compounds)
        {
            nestingKind = GetLarger(nestingKind, compound.NestingKind);
        }

        return nestingKind;
    }

    private static CssCompoundSelector CreateAnchor(CssNestingKind nestingKind)
    {
        CssSimpleSelector anchor = nestingKind switch
        {
            CssNestingKind.Rule => new CssNestingSelector(),
            CssNestingKind.Scope => new CssPseudoClassSelector(CssPseudoClass.Scope, ScopeName),
            _ => throw new ArgumentOutOfRangeException(nameof(nestingKind), nestingKind, "Such a rule does not contain selectors."),
        };
        return new CssCompoundSelector([anchor], CssCombinator.None, true);
    }

    // The compounds arrive from left to right.
    private CssSelector CreateSelector(ImmutableArray<CssCompoundSelector>.Builder compounds, int start)
    {
        compounds.Reverse();
        return new CssSelector(compounds.DrainToImmutable(), new CssSourceRange(start, _compoundEnd));
    }

    // Reads all compounds that follow after the first one. The result is false if there is an
    // error.
    private bool ReadOtherCompounds(ImmutableArray<CssCompoundSelector>.Builder compounds)
    {
        while (ReadCombinator() is not CssCombinator.None and var combinator)
        {
            var followsPseudoElement = HasPseudoElement(compounds[^1]);
            if (!ReadCompound(combinator, compounds))
            {
                // White space at the end is not a combinator.
                return combinator is CssCombinator.Descendant;
            }

            if (followsPseudoElement)
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasPseudoElement(CssCompoundSelector compound)
    {
        foreach (var selector in compound.Selectors)
        {
            if (selector is CssPseudoElementSelector)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsCombinatorNext()
    {
        var token = _stream.Peek();
        return token.Kind is CssTokenKind.Delimiter && token.Delimiter is '+' or '~' or '>';
    }

    private CssCombinator ReadCombinator()
    {
        var hasWhiteSpace = _stream.Peek().Kind is CssTokenKind.WhiteSpace;
        _stream.SkipWhiteSpace();
        if (IsCombinatorNext())
        {
            return _stream.ReadAndSkipWhiteSpace().Delimiter switch
            {
                '+' => CssCombinator.NextSibling,
                '~' => CssCombinator.SubsequentSibling,
                _ => CssCombinator.Child,
            };
        }

        return hasWhiteSpace
            ? CssCombinator.Descendant
            : CssCombinator.None;
    }
}
