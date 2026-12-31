// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css.Selectors;
using HyperText.Dom;

namespace HyperText.Style.Selectors;

// The host of a shadow tree, as the style sheets inside of the tree see it. Its name, its
// attributes and its place are hidden, and only selectors such as ":host" match it.
internal sealed partial class SelectorMatcher
{
    // Whether a compound can match the host of the shadow tree that the style sheet is in.
    public static bool FindsHost(CssCompoundSelector compound)
    {
        foreach (var selector in compound.Selectors)
        {
            var findsHost = selector switch
            {
                CssPseudoClassSelector { PseudoClass: CssPseudoClass.Host or CssPseudoClass.HostContext or CssPseudoClass.Scope } => true,
                CssPseudoClassSelector { Selectors: { } arguments } => FindsHost(arguments),
                CssNestingSelector => true,
                _ => false,
            };
            if (findsHost)
            {
                return true;
            }
        }

        return false;
    }

    private static bool FindsHost(CssSelectorList selectors)
    {
        foreach (var selector in selectors.Selectors)
        {
            if (FindsHost(selector.Compounds[0]))
            {
                return true;
            }
        }

        return false;
    }

    // The result is null for a selector that is about something else than the host. Then ":not()"
    // with this selector does not match either.
    private bool? MatchesHost(CssCompoundSelector compound, Element host, SelectorContext context, bool allowsPseudoElement)
    {
        var isMatch = true;
        var isAboutHost = false;
        foreach (var selector in compound.Selectors)
        {
            // These two say more about the host, but do not find it on their own.
            var isAddition = selector is CssPseudoElementSelector or CssPseudoClassSelector { PseudoClass: CssPseudoClass.Has };
            var result = selector switch
            {
                CssPseudoElementSelector pseudoElement => allowsPseudoElement && MatchesPseudoElement(pseudoElement, host, context),
                CssPseudoClassSelector pseudoClass => MatchesHost(pseudoClass, host, context),
                CssNestingSelector => context is { Parents: { } parents, Outer: { } outer }
                    ? MatchesHost(parents, host, outer)
                    : IsScope(host, context),
                _ => null,
            };
            if (result is not { } isPartMatch)
            {
                return null;
            }

            isMatch &= isPartMatch;
            isAboutHost |= !isAddition;
        }

        return isAboutHost
            ? isMatch
            : null;
    }

    private bool? MatchesHost(CssPseudoClassSelector selector, Element host, SelectorContext context)
    {
        switch (selector.PseudoClass)
        {
            case CssPseudoClass.Host:
            case CssPseudoClass.HostContext:
            case CssPseudoClass.Scope:
            case CssPseudoClass.Has:
                return MatchesPseudoClass(selector, host, context);
            case CssPseudoClass.Is:
            case CssPseudoClass.Where:
            case CssPseudoClass.Any:
                return selector.Selectors is { } alternatives
                    ? MatchesHost(alternatives, host, context)
                    : null;
            case CssPseudoClass.Not:
                return selector.Selectors is { } excluded
                    ? !MatchesHost(excluded, host, context)
                    : null;
            default:
                return null;
        }
    }

    private bool? MatchesHost(CssSelectorList selectors, Element host, SelectorContext context)
    {
        var result = default(bool?);
        foreach (var selector in selectors.Selectors)
        {
            // The surroundings of the host are hidden, too.
            var isMatch = selector.Compounds.Length == 1
                ? MatchesHost(selector.Compounds[0], host, context, false)
                : null;
            if (isMatch is true)
            {
                return true;
            }

            result ??= isMatch;
        }

        return result;
    }
}
