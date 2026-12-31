// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// The description of valid values in "@property", "@function" and "attr()", such as "<length> |
// auto".
internal sealed class CssSyntax
{
    // The syntax "*", which every value has.
    public static readonly CssSyntax Universal = new([]);

    // The alternatives. A universal syntax does not have any.
    public ImmutableArray<CssSyntaxComponent> Components { get; }

    public bool IsUniversal => Components.IsEmpty;

    private CssSyntax(ImmutableArray<CssSyntaxComponent> components)
    {
        Components = components;
    }

    // Reads the string of an "@property" rule. Unlike in a style sheet, a comment or a word that
    // starts with "-" is an error there.
    public static CssSyntax? Parse(string text)
    {
        if (text.Contains("/*", StringComparison.Ordinal))
        {
            return null;
        }

        var stream = new CssTokenStream(text);
        stream.SkipWhiteSpace();
        if (stream.IsAtEnd || Read(stream) is not { } syntax || !stream.IsAtEnd)
        {
            return null;
        }

        foreach (var component in syntax.Components)
        {
            if (component.Word is not null && component.Word.StartsWith('-'))
            {
                return null;
            }
        }

        return syntax;
    }

    // The result is null if the text is not a valid syntax. Then the stream is at the same place as
    // before.
    public static CssSyntax? Read(CssTokenStream stream)
    {
        if (stream.Peek().IsDelimiter('*'))
        {
            stream.ReadAndSkipWhiteSpace();
            return Universal;
        }

        var start = stream.Position;
        var components = ImmutableArray.CreateBuilder<CssSyntaxComponent>();
        do
        {
            if (ReadComponent(stream) is not { } component)
            {
                stream.Restore(start);
                return null;
            }

            components.Add(component);
        }
        while (SkipDelimiter(stream, '|'));

        return new CssSyntax(components.DrainToImmutable());
    }

    // Reads a syntax that has a single alternative, as in the parameters of "@function".
    public static CssSyntax? ReadSingle(CssTokenStream stream)
    {
        var start = stream.Position;
        if (ReadComponent(stream) is { } component)
        {
            return new CssSyntax([component]);
        }

        stream.Restore(start);
        return null;
    }

    public bool Contains(CssSyntaxType type)
    {
        foreach (var component in Components)
        {
            if (component.Type == type)
            {
                return true;
            }
        }

        return false;
    }

    public override string ToString()
    {
        if (IsUniversal)
        {
            return "*";
        }

        var output = new StringBuilder();
        foreach (var component in Components)
        {
            if (output.Length > 0)
            {
                output.Append(" | ");
            }

            component.AppendTo(output);
        }

        return output.ToString();
    }

    private static CssSyntaxComponent? ReadComponent(CssTokenStream stream)
    {
        CssSyntaxType type;
        string? word = null;
        ref readonly var token = ref stream.Peek();
        if (token.IsDelimiter('<'))
        {
            stream.Read();
            if (stream.Peek().Kind is not CssTokenKind.Identifier || CssSyntaxComponent.FindType(stream.Read().Text.Span) is not { } namedType)
            {
                return null;
            }

            if (!stream.Peek().IsDelimiter('>'))
            {
                return null;
            }

            stream.Read();
            type = namedType;
        }
        else if (CssIdentifierRules.IsCustom(token))
        {
            word = stream.Read().Text.ToString();
            type = CssSyntaxType.Word;
        }
        else
        {
            return null;
        }

        var repetition = ReadRepetition(stream);
        stream.SkipWhiteSpace();

        // A list of transforms already repeats.
        return type is CssSyntaxType.TransformList && repetition is not CssSyntaxRepetition.None
            ? null
            : new CssSyntaxComponent(type, repetition, word);
    }

    private static CssSyntaxRepetition ReadRepetition(CssTokenStream stream)
    {
        if (SkipDelimiter(stream, '#'))
        {
            return CssSyntaxRepetition.CommaSeparated;
        }

        return SkipDelimiter(stream, '+')
            ? CssSyntaxRepetition.SpaceSeparated
            : CssSyntaxRepetition.None;
    }

    private static bool SkipDelimiter(CssTokenStream stream, char delimiter)
    {
        if (!stream.Peek().IsDelimiter(delimiter))
        {
            return false;
        }

        stream.ReadAndSkipWhiteSpace();
        return true;
    }
}
