// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css.Syntax;

namespace HyperText.Css.Conditions;

// Reads the conditions of the function "if()", such as "media(print) or style(--a: 1)". All tests
// are functions.
internal sealed class CssIfConditionParser : CssConditionParser
{
    public CssIfConditionParser(CssTokenStream stream, CssParserContext context)
        : base(stream, context)
    {
    }

    // Also reads the word "else", which is always true.
    public CssCondition? ReadTest()
    {
        return SkipWord("else")
            ? new CssKnownCondition(true)
            : Read();
    }

    protected override CssCondition? ReadLeaf()
    {
        return null;
    }

    protected override CssCondition? ReadFunction()
    {
        if (IsFunction("supports"))
        {
            return ReadSupports();
        }

        if (IsFunction("media"))
        {
            return ReadMedia();
        }

        return IsFunction("style")
            ? ReadStyle()
            : null;
    }

    private CssCondition? ReadStyle()
    {
        var parser = new CssFunctionConditionParser(Stream, Context, CssFeatureScopes.None);
        var condition = parser.ReadContent("style", out var hasRest);
        HasFailed |= hasRest;
        return condition;
    }

    private CssKnownCondition? ReadSupports()
    {
        using var block = Stream.EnterBlock();
        var parser = new CssSupportsParser(Stream, Context, new());
        var start = Stream.Position;
        if (parser.Read() is { } isSupported)
        {
            HasFailed |= !Stream.IsAtEnd;
            return Stream.IsAtEnd
                ? new CssKnownCondition(isSupported)
                : null;
        }

        // A declaration does not need parentheses of its own.
        Stream.Restore(start);
        Stream.SkipWhiteSpace();
        return parser.ReadDeclaration() && Stream.IsAtEnd
            ? new CssKnownCondition(true)
            : null;
    }

    private CssCondition? ReadMedia()
    {
        using var block = Stream.EnterBlock();
        Stream.SkipWhiteSpace();
        var parser = new CssMediaConditionParser(Stream, Context);
        var start = Stream.Position;
        var condition = parser.Read();
        if (condition is null)
        {
            Stream.Restore(start);
            condition = parser.ReadFeature();
        }

        if (condition is null)
        {
            return null;
        }

        HasFailed |= !Stream.IsAtEnd;
        return HasFailed
            ? null
            : new CssNestedCondition("media", condition);
    }
}
