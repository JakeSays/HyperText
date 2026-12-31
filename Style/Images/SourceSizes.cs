// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Conditions;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Style.Environment;

namespace HyperText.Style.Images;

// Reads the attribute "sizes", which contains the width of an image for the time before the layout.
internal static class SourceSizes
{
    private const string Automatic = "auto";

    // The result is in CSS pixels. If a valid size is missing, it is the width of the window. The
    // word "auto" stands for the width in the layout, if that is known.
    public static float FindWidth(string? text, StyleEnvironment environment, CssParserContext context, float? layoutWidth = null)
    {
        return text is null
            ? environment.Media.Width
            : FindSize(text, new MediaEvaluator(environment), context, layoutWidth) ?? environment.Media.Width;
    }

    // Finds the first size whose condition applies.
    private static float? FindSize(string text, MediaEvaluator evaluator, CssParserContext context, float? layoutWidth)
    {
        var stream = new CssTokenStream(text, 0, context.Options, []);
        var reader = new CssValueReader(stream, context, CssValueMode.Standard);
        while (!stream.IsAtEnd)
        {
            stream.SkipWhiteSpace();
            if (IsAutomatic(stream))
            {
                if (layoutWidth is not null)
                {
                    return layoutWidth;
                }

                // Only an image that is loaded later can have the size of the layout. The next size
                // is for all others.
                stream.ReadAndSkipWhiteSpace();
            }
            else
            {
                var start = stream.Position;
                var condition = new CssMediaConditionParser(stream, context).Read();
                if (condition is null || !evaluator.Matches(condition))
                {
                    // A calculation looks like a condition with an unknown function.
                    stream.Restore(start);
                }

                if (ReadSize(stream, reader, evaluator) is { } size)
                {
                    return size;
                }
            }

            stream.SkipUntil(CssTokenKind.Comma);
            if (!stream.IsAtEnd)
            {
                stream.Read();
            }
        }

        return null;
    }

    private static bool IsAutomatic(CssTokenStream stream)
    {
        ref readonly var token = ref stream.Peek();
        return token.Kind is CssTokenKind.Identifier && token.Text.Span.Equals(Automatic, StringComparison.OrdinalIgnoreCase);
    }

    private static float? ReadSize(CssTokenStream stream, CssValueReader reader, MediaEvaluator evaluator)
    {
        if (reader.ReadLength(CssNumberRange.NonNegative) is not { } length)
        {
            return null;
        }

        stream.SkipWhiteSpace();
        var isComplete = stream.IsAtEnd || stream.Peek().Kind is CssTokenKind.Comma;
        return isComplete && evaluator.FindNumber(length) is { } size and >= 0
            ? (float)size
            : null;
    }
}
