// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.Syntax;

namespace HyperText.Css.Selectors;

// Compound selectors, and the simple selectors other than pseudo-classes and pseudo-elements.
internal sealed partial class CssSelectorParser
{
    private const string ScopeName = "scope";

    // The namespace of type selectors that do not have a prefix. Null stands for all namespaces.
    private string? DefaultNamespace => _state.IgnoresDefaultNamespace
        ? null
        : _namespaces.Default;

    // Appends the compound, which consists of several parts if it contains a pseudo-element for another element. The result is
    // false if the compound is missing. That is not always an error, for example at the end of the text.
    private bool ReadCompound(CssCombinator combinator, ImmutableArray<CssCompoundSelector>.Builder compounds)
    {
        var outerState = _state;
        var selectors = new List<CssSimpleSelector>();
        var isFound = ReadCompound(selectors);
        _state = outerState;
        if (isFound)
        {
            _compoundEnd = _stream.Position;
            AddCompounds(selectors, combinator, compounds);
        }

        return isFound;
    }

    private bool ReadCompound(List<CssSimpleSelector> selectors)
    {
        var hasType = ReadQualifiedName(out var prefix, out var localName);
        if (hasType && _state.PrecedingPseudoElement is not null)
        {
            _hasFailed = true;
            return false;
        }

        while (ReadSimpleSelector() is { } selector)
        {
            selectors.Add(selector);
            if (selector is CssPseudoElementSelector { PseudoElement: var pseudoElement })
            {
                _state.PrecedingPseudoElement = pseudoElement;
            }
        }

        if (!hasType && selectors.Count == 0)
        {
            return false;
        }

        // A comma does not count as the end here. That is a defect of Chromium, but pages see it.
        if (_state.CanIgnoreDefaultNamespace && !hasType && IsAtEndAfterWhiteSpace())
        {
            _state.IgnoresDefaultNamespace = true;
        }

        if (!FindNamespace(prefix, out var namespaceAddress))
        {
            _hasFailed = true;
            return selectors.Count > 0;
        }

        // A prefix for the default namespace is not needed.
        if (namespaceAddress == DefaultNamespace)
        {
            prefix = null;
        }

        AddTypeSelector(selectors, hasType, prefix, namespaceAddress, localName);
        return true;
    }

    // Adds the type selector at the start. "*" is left out if it does not change anything.
    private static void AddTypeSelector(List<CssSimpleSelector> selectors, bool hasType, string? prefix, string? namespaceAddress, string? localName)
    {
        if (selectors.Count == 0)
        {
            selectors.Add(new CssTypeSelector(prefix, namespaceAddress, localName, false));
            return;
        }

        // The host of a shadow tree does not have a name inside of that tree, so "*:host" never matches, but ":host" does.
        var isHost = selectors[0] is CssPseudoClassSelector { PseudoClass: CssPseudoClass.Host or CssPseudoClass.HostContext };
        if (isHost && !hasType)
        {
            return;
        }

        var isUniversal = prefix is null && namespaceAddress is null && localName is null;
        if (!isUniversal || isHost || GetImpliedCombinator(selectors[0]) is not CssCombinator.None)
        {
            var isImplicit = prefix is null && localName is null && !isHost;
            selectors.Insert(0, new CssTypeSelector(prefix, namespaceAddress, localName, isImplicit));
        }
    }

    private static CssCombinator GetImpliedCombinator(CssSimpleSelector selector)
    {
        return selector is CssPseudoElementSelector { PseudoElement: var pseudoElement }
            ? CssPseudoElements.GetImpliedCombinator(pseudoElement)
            : CssCombinator.None;
    }

    // A pseudo-element such as "::part()" starts a compound of its own, because it stands for a different element.
    private static void AddCompounds(List<CssSimpleSelector> selectors, CssCombinator combinator, ImmutableArray<CssCompoundSelector>.Builder compounds)
    {
        var start = 0;
        for (var i = 1; i < selectors.Count; i++)
        {
            if (GetImpliedCombinator(selectors[i]) is not CssCombinator.None and var impliedCombinator)
            {
                compounds.Add(new CssCompoundSelector([.. selectors[start..i]], combinator));
                combinator = impliedCombinator;
                start = i;
            }
        }

        compounds.Add(new CssCompoundSelector([.. selectors[start..]], combinator));
    }

    private bool IsAtEndAfterWhiteSpace()
    {
        var start = _stream.Position;
        _stream.SkipWhiteSpace();
        var isAtEnd = _stream.IsAtEnd;
        _stream.Restore(start);
        return isAtEnd;
    }

    // The result is null at the end of the compound, and after an error.
    private CssSimpleSelector? ReadSimpleSelector()
    {
        var token = _stream.Peek();
        CssSimpleSelector? selector;
        if (token.Kind is CssTokenKind.Hash)
        {
            selector = ReadId();
        }
        else if (token.IsDelimiter('.'))
        {
            selector = ReadClass();
        }
        else if (token.Kind is CssTokenKind.LeftBracket)
        {
            selector = ReadAttribute();
        }
        else if (token.Kind is CssTokenKind.Colon)
        {
            selector = ReadPseudo();
        }
        else if (token.IsDelimiter('&'))
        {
            _stream.Read();
            selector = new CssNestingSelector();
        }
        else
        {
            return null;
        }

        if (selector is null || !IsValidAfterPseudoElement(selector))
        {
            _hasFailed = true;
            return null;
        }

        return selector;
    }

    private bool IsValidAfterPseudoElement(CssSimpleSelector selector)
    {
        return _state.PrecedingPseudoElement is not { } pseudoElement || selector switch
        {
            CssPseudoClassSelector { PseudoClass: var pseudoClass } => CssPseudoClasses.IsValidAfter(pseudoClass, pseudoElement),
            CssPseudoElementSelector { PseudoElement: var next } => CssPseudoElements.IsValidAfter(next, pseudoElement),
            _ => false,
        };
    }

    // Reads a name with an optional prefix, such as "a", "*", "svg|a", "*|a" or "|a". The local name is null for "*".
    private bool ReadQualifiedName(out string? prefix, out string? localName)
    {
        prefix = null;
        localName = null;
        var first = _stream.Peek();
        if (first.Kind is CssTokenKind.Identifier)
        {
            _stream.Read();
            localName = first.Text.ToString();
        }
        else if (first.IsDelimiter('*'))
        {
            _stream.Read();
        }
        else if (first.IsDelimiter('|'))
        {
            // An empty prefix stands for elements outside of all namespaces.
            localName = "";
        }
        else
        {
            return false;
        }

        if (_stream.Peek().IsDelimiter('|'))
        {
            var start = _stream.Position;
            _stream.Read();
            prefix = localName ?? CssNamespacePrefix.Any;
            var second = _stream.Peek();
            if (second.Kind is CssTokenKind.Identifier)
            {
                localName = second.Text.ToString();
            }
            else if (second.IsDelimiter('*'))
            {
                localName = null;
            }
            else
            {
                _stream.Restore(start);
                prefix = null;
                localName = null;
                return false;
            }

            _stream.Read();
        }

        if (_isHtmlDocument && localName is not null)
        {
            localName = CssCharacters.ToLowercase(localName);
        }

        return true;
    }

    // The address is null if the prefix stands for all namespaces. The result is false for an unknown prefix.
    private bool FindNamespace(string? prefix, out string? address)
    {
        switch (prefix)
        {
            case null:
                address = DefaultNamespace;
                return true;
            case "":
                address = "";
                return true;
            case CssNamespacePrefix.Any:
                address = null;
                return true;
            default:
                address = _namespaces.Find(prefix);
                return address is not null;
        }
    }

    private CssIdSelector? ReadId()
    {
        return _stream.Peek().IsId
            ? new CssIdSelector(_stream.Read().Text.ToString())
            : null;
    }

    private CssClassSelector? ReadClass()
    {
        _stream.Read();
        return _stream.Peek().Kind is CssTokenKind.Identifier
            ? new CssClassSelector(_stream.Read().Text.ToString())
            : null;
    }

    private CssAttributeSelector? ReadAttribute()
    {
        using var block = _stream.EnterBlock();
        _stream.SkipWhiteSpace();
        if (!ReadQualifiedName(out var prefix, out var localName) || localName is null)
        {
            return null;
        }

        // The default namespace does not apply to attributes.
        _stream.SkipWhiteSpace();
        if (!FindNamespace(prefix ?? "", out var namespaceAddress))
        {
            return null;
        }

        if (_stream.IsAtEnd)
        {
            return new CssAttributeSelector(prefix, namespaceAddress, localName, CssAttributeMatch.Exists, "", false);
        }

        if (!ReadAttributeMatch(out var match))
        {
            return null;
        }

        var value = _stream.Peek();
        if (value.Kind is not (CssTokenKind.Identifier or CssTokenKind.String))
        {
            return null;
        }

        _stream.ReadAndSkipWhiteSpace();
        var ignoresCase = ReadAttributeFlag();
        return _stream.IsAtEnd
            ? new CssAttributeSelector(prefix, namespaceAddress, localName, match, value.Text.ToString(), ignoresCase)
            : null;
    }

    private bool ReadAttributeMatch(out CssAttributeMatch match)
    {
        match = CssAttributeMatch.Equal;
        var token = _stream.Peek();
        switch (token.Kind)
        {
            case CssTokenKind.IncludeMatch:
                match = CssAttributeMatch.Word;
                break;
            case CssTokenKind.DashMatch:
                match = CssAttributeMatch.Hyphen;
                break;
            case CssTokenKind.PrefixMatch:
                match = CssAttributeMatch.Start;
                break;
            case CssTokenKind.SuffixMatch:
                match = CssAttributeMatch.End;
                break;
            case CssTokenKind.SubstringMatch:
                match = CssAttributeMatch.Substring;
                break;
            case CssTokenKind.Delimiter when token.Delimiter is '=':
                break;
            default:
                return false;
        }

        _stream.ReadAndSkipWhiteSpace();
        return true;
    }

    // The flag "i" after the value. Any other word stays in the stream, where it is an error.
    private bool ReadAttributeFlag()
    {
        var token = _stream.Peek();
        if (token.Kind is not CssTokenKind.Identifier || !token.Text.Span.Equals("i", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        _stream.ReadAndSkipWhiteSpace();
        return true;
    }
}
