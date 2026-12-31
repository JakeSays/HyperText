// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Conditions;

// Media queries with commas between them. One of them has to be true, and an empty list is always
// true.
internal sealed class CssMediaQueryList
{
    public static readonly CssMediaQueryList Empty = new([]);

    public ImmutableArray<CssMediaQuery> Queries { get; }

    private CssMediaQueryList(ImmutableArray<CssMediaQuery> queries)
    {
        Queries = queries;
    }

    // For the attribute "media" of an element.
    public static CssMediaQueryList Parse(string text, CssParserContext context)
    {
        return Read(new CssTokenStream(text, 0, context.Options, []), context);
    }

    // Reads up to the end of the stream. An error only affects the query that contains it.
    public static CssMediaQueryList Read(CssTokenStream stream, CssParserContext context)
    {
        stream.SkipWhiteSpace();
        if (stream.IsAtEnd)
        {
            return Empty;
        }

        var queries = ImmutableArray.CreateBuilder<CssMediaQuery>(1);
        while (true)
        {
            var query = ReadQuery(stream, context);
            var isComplete = stream.IsAtEnd || stream.Peek().Kind is CssTokenKind.Comma;
            var validQuery = isComplete
                ? query ?? CssMediaQuery.Never
                : CssMediaQuery.Never;
            queries.Add(validQuery);
            stream.SkipUntil(CssTokenKind.Comma);
            if (stream.IsAtEnd)
            {
                return new CssMediaQueryList(queries.DrainToImmutable());
            }

            stream.ReadAndSkipWhiteSpace();
        }
    }

    public override string ToString()
    {
        var output = new StringBuilder();
        foreach (var query in Queries)
        {
            if (output.Length > 0)
            {
                output.Append(", ");
            }

            query.AppendTo(output);
        }

        return output.ToString();
    }

    private static CssMediaQuery? ReadQuery(CssTokenStream stream, CssParserContext context)
    {
        var start = stream.Position;
        var kind = CssMediaQueryKind.None;
        if (SkipWord(stream, "not"))
        {
            kind = CssMediaQueryKind.Not;
        }
        else if (SkipWord(stream, "only"))
        {
            kind = CssMediaQueryKind.Only;
        }

        var parser = new CssMediaConditionParser(stream, context);
        if (stream.Peek().Kind is CssTokenKind.Identifier && !IsReserved(stream.Peek().Text.Span))
        {
            var mediaType = CssCharacters.ToLowercase(stream.ReadAndSkipWhiteSpace().Text.ToString());
            if (!SkipWord(stream, "and"))
            {
                return new CssMediaQuery(kind, mediaType, null);
            }

            return parser.Read(false) is { } typeCondition
                ? new CssMediaQuery(kind, mediaType, typeCondition)
                : null;
        }

        stream.Restore(start);
        return parser.Read() is { } condition
            ? new CssMediaQuery(condition)
            : null;
    }

    private static bool SkipWord(CssTokenStream stream, string word)
    {
        if (!IsWord(stream, word))
        {
            return false;
        }

        stream.ReadAndSkipWhiteSpace();
        return true;
    }

    private static bool IsWord(CssTokenStream stream, string word)
    {
        ref readonly var token = ref stream.Peek();
        return token.Kind is CssTokenKind.Identifier && token.Text.Span.Equals(word, StringComparison.OrdinalIgnoreCase);
    }

    // These words cannot be a media type.
    private static bool IsReserved(ReadOnlySpan<char> word)
    {
        return word.Equals("not", StringComparison.OrdinalIgnoreCase)
            || word.Equals("and", StringComparison.OrdinalIgnoreCase)
            || word.Equals("or", StringComparison.OrdinalIgnoreCase)
            || word.Equals("only", StringComparison.OrdinalIgnoreCase)
            || word.Equals("layer", StringComparison.OrdinalIgnoreCase);
    }
}
