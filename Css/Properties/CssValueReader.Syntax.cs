// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Values with a syntax that the page defines, for example for a custom property.
internal sealed partial class CssValueReader
{
    // Reads a text that only consists of the value. The result is null if the value does not fit.
    public static CssValue? ReadSyntax(CssSyntax syntax, string text, CssParserContext context)
    {
        var stream = new CssTokenStream(text, 0, context.Options, []);
        var reader = new CssValueReader(stream, context, CssValueMode.Standard);
        return reader.ReadSyntax(syntax);
    }

    private CssValue? ReadSyntax(CssSyntax syntax)
    {
        _stream.SkipWhiteSpace();
        if (syntax.IsUniversal)
        {
            // A word such as "inherit" has another meaning.
            return ReadUniversalKeyword(false, out _) is null
                ? ReadUnparsed(CssUnparsedOptions.None, out _)
                : null;
        }

        var start = _stream.Position;
        foreach (var component in syntax.Components)
        {
            if (ReadComponent(component) is { } value && _stream.IsAtEnd)
            {
                return value;
            }

            _stream.Restore(start);
        }

        return null;
    }

    private CssValue? ReadComponent(CssSyntaxComponent component)
    {
        switch (component.Repetition)
        {
            case CssSyntaxRepetition.None:
                return ReadType(component);
            case CssSyntaxRepetition.CommaSeparated:
                return ReadCommaList(() => ReadType(component));
            case CssSyntaxRepetition.SpaceSeparated:
                var values = ImmutableArray.CreateBuilder<CssValue>();
                while (!_stream.IsAtEnd && ReadType(component) is { } value)
                {
                    values.Add(value);
                }

                return values.Count == 0
                    ? null
                    : new CssListValue(CssListSeparator.Space, values.DrainToImmutable());
            default:
                throw new InvalidOperationException("The repetition is not defined.");
        }
    }

    private CssValue? ReadType(CssSyntaxComponent component)
    {
        return component.Type switch
        {
            CssSyntaxType.Word => ReadWord(component.Word),
            CssSyntaxType.Angle => ReadAngle(),
            CssSyntaxType.Color => ReadColor(),
            CssSyntaxType.CustomIdentifier => ReadIdentifier(),
            CssSyntaxType.Image => ReadImage(),
            CssSyntaxType.Integer => ReadInteger(),
            CssSyntaxType.Length => ReadLength(CssNumberRange.All),
            CssSyntaxType.LengthPercentage => ReadLengthOrPercentage(CssNumberRange.All),
            CssSyntaxType.Number => ReadNumber(CssNumberRange.All),
            CssSyntaxType.Percentage => ReadPercentage(CssNumberRange.All),
            CssSyntaxType.Resolution => ReadResolution(),
            CssSyntaxType.String => ReadString(),
            CssSyntaxType.Time => ReadTime(CssNumberRange.All),
            CssSyntaxType.TransformFunction => ReadTransform(),
            CssSyntaxType.TransformList => ReadTransformList(),
            CssSyntaxType.Url => ReadUrl(),
            _ => throw new InvalidOperationException("The type is not defined."),
        };
    }

    // The case matters, unlike for the keywords of other properties.
    private CssIdentifierValue? ReadWord(string? word)
    {
        ref readonly var token = ref _stream.Peek();
        return token.Kind is CssTokenKind.Identifier && token.Text.Span.SequenceEqual(word)
            ? new CssIdentifierValue(_stream.ReadAndSkipWhiteSpace().Text.ToString())
            : null;
    }
}
