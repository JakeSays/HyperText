// Copyright 2021 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css.Syntax;

namespace HyperText.Css.Conditions;

// Reads the conditions of "@container", such as "(width > 100px) and style(--theme: dark)".
internal sealed class CssContainerConditionParser : CssConditionParser
{
    private readonly CssFeatureParser _features;

    public CssContainerConditionParser(CssTokenStream stream, CssParserContext context)
        : base(stream, context)
    {
        _features = new CssFeatureParser(stream, context);
    }

    protected override CssCondition? ReadLeaf()
    {
        return _features.Read(CssFeatureScopes.Size) is { } condition && Stream.IsAtEnd
            ? condition
            : null;
    }

    protected override CssCondition? ReadFunction()
    {
        if (IsFunction("style"))
        {
            return ReadFunction("style", CssFeatureScopes.None);
        }

        if (IsFunction("scroll-state"))
        {
            return ReadFunction("scroll-state", CssFeatureScopes.ScrollState);
        }

        return IsFunction("anchored")
            ? ReadFunction("anchored", CssFeatureScopes.Anchored)
            : null;
    }

    private CssCondition? ReadFunction(string name, CssFeatureScopes scope)
    {
        var parser = new CssFunctionConditionParser(Stream, Context, scope);
        var condition = parser.ReadContent(name, out var hasRest);
        HasFailed |= hasRest;
        return condition;
    }
}
