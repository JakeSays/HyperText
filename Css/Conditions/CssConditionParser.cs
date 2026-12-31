// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css.Syntax;

namespace HyperText.Css.Conditions;

// Reads the words "not", "and" and "or" with their parentheses. The derived classes read what is
// inside. A result of null means that there is an error, and then the stream can be anywhere in the
// condition.
internal abstract class CssConditionParser
{
    protected CssTokenStream Stream { get; }

    protected CssParserContext Context { get; }

    // Set if something follows a valid test in the same function. Chromium does not treat that as
    // an unknown condition, so the rule or the declaration is not valid.
    public bool HasFailed { get; protected set; }

    protected CssConditionParser(CssTokenStream stream, CssParserContext context)
    {
        Stream = stream;
        Context = context;
    }

    // Some places only support "and", because the comma has the meaning of "or" there.
    public CssCondition? Read(bool allowsOr = true)
    {
        if (SkipWord("not"))
        {
            return ReadOperand() is { } negated
                ? new CssNotCondition(negated)
                : null;
        }

        if (ReadOperand() is not { } first)
        {
            return null;
        }

        if (IsWord("and"))
        {
            return ReadCombined(first, "and", true);
        }

        return allowsOr && IsWord("or")
            ? ReadCombined(first, "or", false)
            : first;
    }

    // Reads the content of a pair of parentheses. If it is a larger condition again, the result is
    // null.
    protected abstract CssCondition? ReadLeaf();

    // The next token is the start of a function.
    protected abstract CssCondition? ReadFunction();

    // Skips everything up to the end of the block. The result is false if there is something that
    // will never be valid in CSS, such as a broken string.
    public static bool SkipAnyValue(CssTokenStream stream)
    {
        while (!stream.IsAtEnd)
        {
            ref readonly var token = ref stream.Peek();
            if (token.BlockKind is CssBlockKind.Start)
            {
                using var block = stream.EnterTentativeBlock();
                if (!SkipAnyValue(stream) || !block.Complete())
                {
                    return false;
                }
            }
            else if (token.Kind is
                CssTokenKind.BadString or
                CssTokenKind.BadUrl or
                CssTokenKind.RightParenthesis or
                CssTokenKind.RightBracket or
                CssTokenKind.RightBrace)
            {
                return false;
            }
            else
            {
                stream.Read();
            }
        }

        return true;
    }

    protected bool SkipWord(string word)
    {
        if (!IsWord(word))
        {
            return false;
        }

        Stream.ReadAndSkipWhiteSpace();
        return true;
    }

    protected bool IsFunction(string name)
    {
        ref readonly var token = ref Stream.Peek();
        return token.Kind is CssTokenKind.Function && token.Text.Span.Equals(name, StringComparison.OrdinalIgnoreCase);
    }

    private bool IsWord(string word)
    {
        ref readonly var token = ref Stream.Peek();
        return token.Kind is CssTokenKind.Identifier && token.Text.Span.Equals(word, StringComparison.OrdinalIgnoreCase);
    }

    private CssCombinedCondition? ReadCombined(CssCondition first, string word, bool requiresAll)
    {
        var operands = ImmutableArray.CreateBuilder<CssCondition>();
        operands.Add(first);
        while (SkipWord(word))
        {
            if (ReadOperand() is not { } operand)
            {
                return null;
            }

            operands.Add(operand);
        }

        return new CssCombinedCondition(requiresAll, operands.DrainToImmutable());
    }

    private CssCondition? ReadOperand()
    {
        var kind = Stream.Peek().Kind;
        if (kind is CssTokenKind.LeftParenthesis)
        {
            if (ReadParentheses() is { } condition)
            {
                return new CssNestedCondition("", condition);
            }
        }
        else if (kind is CssTokenKind.Function)
        {
            var start = Stream.Position;
            if (ReadFunction() is { } function)
            {
                Stream.SkipWhiteSpace();
                return function;
            }

            if (HasFailed)
            {
                return null;
            }

            Stream.Restore(start);
        }
        else
        {
            return null;
        }

        return ReadUnknown();
    }

    private CssCondition? ReadParentheses()
    {
        CssCondition? condition;
        using (var block = Stream.EnterTentativeBlock())
        {
            Stream.SkipWhiteSpace();
            var start = Stream.Position;
            condition = ReadLeaf();
            if (condition is null)
            {
                Stream.Restore(start);
                condition = Read();
            }

            if (condition is null || !block.Complete())
            {
                return null;
            }
        }

        Stream.SkipWhiteSpace();
        return condition;
    }

    private CssUnknownCondition? ReadUnknown()
    {
        var start = Stream.Position;
        using (Stream.EnterBlock())
        {
            if (!SkipAnyValue(Stream))
            {
                return null;
            }
        }

        var text = Stream.GetCompleteText(Stream.GetText(start, Stream.Position - start));
        Stream.SkipWhiteSpace();
        return new CssUnknownCondition(text);
    }
}
