// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Selectors;

// Pseudo-classes and pseudo-elements with their arguments.
internal sealed partial class CssSelectorParser
{
    private CssSimpleSelector? ReadPseudo()
    {
        _stream.Read();
        var hasTwoColons = _stream.Peek().Kind is CssTokenKind.Colon;
        if (hasTwoColons)
        {
            _stream.Read();
        }

        var token = _stream.Peek();
        if (token.Kind is not (CssTokenKind.Identifier or CssTokenKind.Function))
        {
            return null;
        }

        var name = CssCharacters.ToLowercase(token.Text.ToString());
        var hasArguments = token.Kind is CssTokenKind.Function;
        if (CssPseudoElements.Find(name, hasArguments) is { } pseudoElement && (hasTwoColons || CssPseudoElements.AllowsSingleColon(pseudoElement)))
        {
            return _state.DisallowsPseudoElements
                ? null
                : ReadPseudoElement(pseudoElement, name, hasArguments);
        }

        if (hasTwoColons || CssPseudoClasses.Find(name, hasArguments) is not { } pseudoClass || (pseudoClass is CssPseudoClass.Has && _state.IsInsideHas))
        {
            return null;
        }

        if (pseudoClass is CssPseudoClass.CurrentOption or CssPseudoClass.HasDataList or CssPseudoClass.InThemedField && !_isBuiltIn)
        {
            return null;
        }

        return ReadPseudoClass(pseudoClass, name, hasArguments);
    }

    private CssPseudoClassSelector? ReadPseudoClass(CssPseudoClass pseudoClass, string name, bool hasArguments)
    {
        if (!hasArguments)
        {
            _stream.Read();
            return new CssPseudoClassSelector(pseudoClass, name);
        }

        using var block = _stream.EnterBlock();
        _stream.SkipWhiteSpace();
        var outerState = _state;
        var selector = ReadPseudoClassArguments(pseudoClass, name);
        _state = outerState;
        return _stream.IsAtEnd
            ? selector
            : null;
    }

    private CssPseudoClassSelector? ReadPseudoClassArguments(CssPseudoClass pseudoClass, string name)
    {
        switch (pseudoClass)
        {
            case CssPseudoClass.Is:
            case CssPseudoClass.Where:
                _state.DisallowsPseudoElements = true;
                _state.CanIgnoreDefaultNamespace = true;
                return CreatePseudoClass(pseudoClass, name, ReadForgivingList());
            case CssPseudoClass.Not:
                _state.DisallowsPseudoElements = true;
                _state.CanIgnoreDefaultNamespace = true;
                return CreatePseudoClass(pseudoClass, name, ReadArgumentList());
            case CssPseudoClass.Has:
                _state.DisallowsPseudoElements = true;
                _state.CanIgnoreDefaultNamespace = true;
                _state.IsInsideHas = true;
                return CreatePseudoClass(pseudoClass, name, ReadRelativeList());
            case CssPseudoClass.Any:
                _state.DisallowsPseudoElements = true;
                _state.AllowsOnlyCompounds = true;
                return CreatePseudoClass(pseudoClass, name, ReadCompoundList());
            case CssPseudoClass.Host:
            case CssPseudoClass.HostContext:
                _state.DisallowsPseudoElements = true;
                _state.AllowsOnlyCompounds = true;
                var hostSelectors = ReadCompoundList();
                return hostSelectors?.Selectors.Length == 1
                    ? CreatePseudoClass(pseudoClass, name, hostSelectors)
                    : null;
            case CssPseudoClass.NthChild:
            case CssPseudoClass.NthLastChild:
            case CssPseudoClass.NthOfType:
            case CssPseudoClass.NthLastOfType:
                return ReadPosition(pseudoClass, name);
            case CssPseudoClass.Dir:
            case CssPseudoClass.State:
                return ReadIdentifier() is { } argument
                    ? new CssPseudoClassSelector(pseudoClass, name, [argument])
                    : null;
            case CssPseudoClass.Lang:
                return ReadLanguages() is { } languages
                    ? new CssPseudoClassSelector(pseudoClass, name, languages)
                    : null;
            case CssPseudoClass.ActiveViewTransitionType:
                return ReadIdentifiers() is { } arguments
                    ? new CssPseudoClassSelector(pseudoClass, name, arguments)
                    : null;
            default:
                throw new ArgumentOutOfRangeException(nameof(pseudoClass), pseudoClass, "The pseudo-class does not have arguments.");
        }
    }

    private static CssPseudoClassSelector? CreatePseudoClass(CssPseudoClass pseudoClass, string name, CssSelectorList? selectors)
    {
        return selectors is null
            ? null
            : new CssPseudoClassSelector(pseudoClass, name, selectors);
    }

    // Reads the argument of ":nth-child()", for example "2n+1 of .a". The part with "of" does not
    // exist for types.
    private CssPseudoClassSelector? ReadPosition(CssPseudoClass pseudoClass, string name)
    {
        if (!CssPositionFormula.Read(_stream, out var formula))
        {
            return null;
        }

        _stream.SkipWhiteSpace();
        if (_stream.IsAtEnd)
        {
            return new CssPseudoClassSelector(pseudoClass, name, formula, null);
        }

        // Unlike other keywords, Chromium only knows this one in lowercase.
        var token = _stream.Peek();
        if (pseudoClass is not (CssPseudoClass.NthChild or CssPseudoClass.NthLastChild) || token.Kind is not CssTokenKind.Identifier || token.Text.Span is not "of")
        {
            return null;
        }

        _stream.ReadAndSkipWhiteSpace();
        return ReadList(CssNestingKind.None) is { } selectors
            ? new CssPseudoClassSelector(pseudoClass, name, formula, selectors)
            : null;
    }

    private string? ReadIdentifier()
    {
        return _stream.Peek().Kind is CssTokenKind.Identifier
            ? _stream.ReadAndSkipWhiteSpace().Text.ToString()
            : null;
    }

    // Reads the argument of ":lang()". A language with a "*" has to be in quotation marks.
    private ImmutableArray<string>? ReadLanguages()
    {
        var languages = ImmutableArray.CreateBuilder<string>();
        do
        {
            if (_stream.Peek().Kind is not (CssTokenKind.Identifier or CssTokenKind.String))
            {
                return null;
            }

            languages.Add(_stream.ReadAndSkipWhiteSpace().Text.ToString());
        }
        while (ReadComma());

        return languages.DrainToImmutable();
    }

    // Reads identifiers that are separated by commas.
    private ImmutableArray<string>? ReadIdentifiers()
    {
        var identifiers = ImmutableArray.CreateBuilder<string>();
        do
        {
            if (ReadIdentifier() is not { } identifier)
            {
                return null;
            }

            identifiers.Add(identifier);
        }
        while (ReadComma());

        return identifiers.DrainToImmutable();
    }

    private CssPseudoElementSelector? ReadPseudoElement(CssPseudoElement pseudoElement, string name, bool hasArguments)
    {
        if (!hasArguments)
        {
            _stream.Read();
            return new CssPseudoElementSelector(pseudoElement, name);
        }

        using var block = _stream.EnterBlock();
        _stream.SkipWhiteSpace();
        var outerState = _state;
        var selector = ReadPseudoElementArguments(pseudoElement, name);
        _state = outerState;
        return _stream.IsAtEnd
            ? selector
            : null;
    }

    private CssPseudoElementSelector? ReadPseudoElementArguments(CssPseudoElement pseudoElement, string name)
    {
        switch (pseudoElement)
        {
            case CssPseudoElement.Cue:
                _state.DisallowsPseudoElements = true;
                _state.AllowsOnlyCompounds = true;
                _state.IgnoresDefaultNamespace = true;
                return ReadCompoundList() is { } cueSelectors
                    ? new CssPseudoElementSelector(pseudoElement, name, cueSelectors)
                    : null;
            case CssPseudoElement.Slotted:
                _state.DisallowsPseudoElements = true;
                _state.AllowsOnlyCompounds = true;
                return ReadSingleCompound() is { } slottedSelector
                    ? new CssPseudoElementSelector(pseudoElement, name, new CssSelectorList([slottedSelector]))
                    : null;
            case CssPseudoElement.Part:
                return ReadParts() is { } parts
                    ? new CssPseudoElementSelector(pseudoElement, name, false, parts)
                    : null;
            case CssPseudoElement.Picker:
                // The only control with such a part is "select", so its name appears in lowercase.
                return ReadIdentifier() is { } control && control.Equals("select", StringComparison.OrdinalIgnoreCase)
                    ? new CssPseudoElementSelector(pseudoElement, name, false, ["select"])
                    : null;
            case CssPseudoElement.Highlight:
                return ReadUniversalOrIdentifier(pseudoElement, name);
            case CssPseudoElement.ScrollButton:
                return ReadUniversalOrIdentifier(pseudoElement, name) is { } button && (button.IsUniversal || IsScrollDirection(button.Arguments[0]))
                    ? button
                    : null;
            case CssPseudoElement.ViewTransitionGroup:
            case CssPseudoElement.ViewTransitionGroupChildren:
            case CssPseudoElement.ViewTransitionImagePair:
            case CssPseudoElement.ViewTransitionOld:
            case CssPseudoElement.ViewTransitionNew:
                return ReadViewTransition(pseudoElement, name);
            default:
                throw new ArgumentOutOfRangeException(nameof(pseudoElement), pseudoElement, "The pseudo-element does not have arguments.");
        }
    }

    // Reads identifiers with white space between them.
    private ImmutableArray<string>? ReadParts()
    {
        var parts = ImmutableArray.CreateBuilder<string>();
        do
        {
            if (ReadIdentifier() is not { } part)
            {
                return null;
            }

            parts.Add(part);
        }
        while (!_stream.IsAtEnd);

        return parts.DrainToImmutable();
    }

    private CssPseudoElementSelector? ReadUniversalOrIdentifier(CssPseudoElement pseudoElement, string name)
    {
        if (_stream.Peek().IsDelimiter('*'))
        {
            _stream.ReadAndSkipWhiteSpace();
            return new CssPseudoElementSelector(pseudoElement, name, true, []);
        }

        return ReadIdentifier() is { } identifier
            ? new CssPseudoElementSelector(pseudoElement, name, false, [identifier])
            : null;
    }

    private static bool IsScrollDirection(string text)
    {
        return CssCharacters.ToLowercase(text) is "up" or "down" or "left" or "right" or "block-start" or "block-end" or "inline-start" or "inline-end";
    }

    // Reads the name of a transition and its classes, such as "header.slow", "*" or ".slow". As in
    // Chromium, white space is possible after a name, but not after "*".
    private CssPseudoElementSelector? ReadViewTransition(CssPseudoElement pseudoElement, string name)
    {
        var arguments = ImmutableArray.CreateBuilder<string>();
        var isUniversal = _stream.Peek().IsDelimiter('.') || _stream.Peek().IsDelimiter('*');
        if (_stream.Peek().IsDelimiter('*'))
        {
            _stream.Read();
        }
        else if (!isUniversal && !ReadTransitionPart(arguments))
        {
            return null;
        }

        while (!_stream.IsAtEnd && _stream.Peek().Kind is not CssTokenKind.WhiteSpace)
        {
            if (!_stream.Peek().IsDelimiter('.'))
            {
                return null;
            }

            _stream.Read();
            if (!ReadTransitionPart(arguments))
            {
                return null;
            }
        }

        _stream.SkipWhiteSpace();
        return new CssPseudoElementSelector(pseudoElement, name, isUniversal, arguments.DrainToImmutable());
    }

    private bool ReadTransitionPart(ImmutableArray<string>.Builder arguments)
    {
        if (!CssIdentifierRules.IsCustom(_stream.Peek()))
        {
            return false;
        }

        arguments.Add(_stream.ReadAndSkipWhiteSpace().Text.ToString());
        return true;
    }
}
