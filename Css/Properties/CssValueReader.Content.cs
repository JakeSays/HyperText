// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Generated content, counters, lists and the mouse pointer.
internal sealed partial class CssValueReader
{
    // Reads the parts of the content, and after "/" a text for those who cannot see them.
    private CssValue? ReadContent()
    {
        if (ReadKeyword(CssValueKeyword.None, CssValueKeyword.Normal) is { } keyword)
        {
            return keyword;
        }

        var parts = ImmutableArray.CreateBuilder<CssValue>();
        while (ReadContentPart() is { } part)
        {
            parts.Add(part);
        }

        if (parts.Count == 0)
        {
            return null;
        }

        var content = new CssListValue(CssListSeparator.Space, parts.DrainToImmutable());
        if (!SkipSlash())
        {
            return new CssListValue(CssListSeparator.Slash, [content]);
        }

        while (ReadAlternativePart() is { } part)
        {
            parts.Add(part);
        }

        if (parts.Count == 0)
        {
            return null;
        }

        var alternative = new CssListValue(CssListSeparator.Space, parts.DrainToImmutable());
        return new CssListValue(CssListSeparator.Slash, [content, alternative]);
    }

    private CssValue? ReadAlternativePart()
    {
        return (CssValue?)ReadString() ?? ReadCounterText();
    }

    private CssValue? ReadContentPart()
    {
        return ReadImage()
            ?? ReadKeyword(CssValueKeyword.OpenQuote, CssValueKeyword.CloseQuote, CssValueKeyword.NoOpenQuote, CssValueKeyword.NoCloseQuote)
            ?? ReadString()
            ?? ReadCounterText();
    }

    private CssValue? ReadCounterText()
    {
        return PeekFunction() switch
        {
            CssValueKeyword.Counter => ReadFunction(() => ReadCounterArguments(false)),
            CssValueKeyword.Counters => ReadFunction(() => ReadCounterArguments(true)),
            _ => null,
        };
    }

    private CssCounterTextValue? ReadCounterArguments(bool hasSeparator)
    {
        if (ReadIdentifier() is not { } name)
        {
            return null;
        }

        string? separator = null;
        if (hasSeparator)
        {
            if (!SkipComma() || ReadString() is not { } text)
            {
                return null;
            }

            separator = text.Text;
        }

        if (!SkipComma())
        {
            return new CssCounterTextValue(name.Name, separator, new CssIdentifierValue("decimal"));
        }

        // The word "none" is only possible here, for old pages.
        CssValue? style = SkipKeyword(CssValueKeyword.None)
            ? new CssIdentifierValue("none")
            : ReadCounterSymbols();
        style ??= ReadCounterStyleName();
        return style is null
            ? null
            : new CssCounterTextValue(name.Name, separator, style);
    }

    private CssValue? ReadCounterIncrement()
    {
        return ReadCounterChanges(1);
    }

    private CssValue? ReadCounterStart()
    {
        return ReadCounterChanges(0);
    }

    private CssValue? ReadCounterChanges(int defaultNumber)
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        var changes = ImmutableArray.CreateBuilder<CssValue>();
        while (PeekKeyword() is not CssValueKeyword.None && ReadIdentifier() is { } name)
        {
            var number = ReadInteger() ?? CssNumericValue.Create(defaultNumber, CssUnit.Integer);
            changes.Add(new CssCounterValue(name.Name, number));
        }

        return changes.Count == 0
            ? null
            : new CssListValue(CssListSeparator.Space, changes.DrainToImmutable());
    }

    private CssValue? ReadListStyleType()
    {
        return (CssValue?)ReadKeyword(CssValueKeyword.None) ?? ReadCounterSymbols() ?? ReadCounterStyleName() ?? (CssValue?)ReadString();
    }

    // Pairs of strings, one pair for each level of quotes.
    private CssValue? ReadQuotes()
    {
        if (ReadKeyword(CssValueKeyword.Auto, CssValueKeyword.None) is { } keyword)
        {
            return keyword;
        }

        var strings = ImmutableArray.CreateBuilder<CssValue>();
        while (ReadString() is { } text)
        {
            strings.Add(text);
        }

        return strings.Count == 0 || strings.Count % 2 != 0
            ? null
            : new CssListValue(CssListSeparator.Space, strings.DrainToImmutable());
    }

    // Images with a comma after each of them, and then a word.
    private CssValue? ReadCursor()
    {
        var cursors = ImmutableArray.CreateBuilder<CssValue>();
        while (ReadImage(CssImageOptions.Set) is { } image)
        {
            int? hotspotX = null;
            int? hotspotY = null;
            if (ReadNumber(CssNumberRange.All) is { } x)
            {
                hotspotX = FindKnownInteger(x);
                if (hotspotX is null || ReadNumber(CssNumberRange.All) is not { } y)
                {
                    return null;
                }

                hotspotY = FindKnownInteger(y);
                if (hotspotY is null)
                {
                    return null;
                }
            }

            cursors.Add(new CssCursorImageValue(image, hotspotX, hotspotY));
            if (!SkipComma())
            {
                return null;
            }
        }

        if (ReadCursorKeyword() is not { } keyword)
        {
            return null;
        }

        if (cursors.Count == 0)
        {
            return keyword;
        }

        cursors.Add(keyword);
        return new CssListValue(CssListSeparator.Comma, cursors.DrainToImmutable());
    }

    // The word "hand" is from an old browser.
    private CssKeywordValue? ReadCursorKeyword()
    {
        if (PeekKeyword() is not { } keyword)
        {
            return null;
        }

        if (keyword is CssValueKeyword.Hand && _mode is CssValueMode.Quirks)
        {
            _stream.ReadAndSkipWhiteSpace();
            return CssKeywordValue.Create(CssValueKeyword.Pointer);
        }

        return IsCursor(keyword)
            ? ReadKeyword(keyword)
            : null;
    }

    private static bool IsCursor(CssValueKeyword keyword)
    {
        return keyword is
            CssValueKeyword.Auto or
            CssValueKeyword.Default or
            CssValueKeyword.None or
            CssValueKeyword.ContextMenu or
            CssValueKeyword.Help or
            CssValueKeyword.Pointer or
            CssValueKeyword.Progress or
            CssValueKeyword.Wait or
            CssValueKeyword.Cell or
            CssValueKeyword.Crosshair or
            CssValueKeyword.Text or
            CssValueKeyword.VerticalText or
            CssValueKeyword.Alias or
            CssValueKeyword.Copy or
            CssValueKeyword.Move or
            CssValueKeyword.NoDrop or
            CssValueKeyword.NotAllowed or
            CssValueKeyword.Grab or
            CssValueKeyword.Grabbing or
            CssValueKeyword.AllScroll or
            CssValueKeyword.ColResize or
            CssValueKeyword.RowResize or
            CssValueKeyword.NResize or
            CssValueKeyword.EResize or
            CssValueKeyword.SResize or
            CssValueKeyword.WResize or
            CssValueKeyword.NeResize or
            CssValueKeyword.NwResize or
            CssValueKeyword.SeResize or
            CssValueKeyword.SwResize or
            CssValueKeyword.EwResize or
            CssValueKeyword.NsResize or
            CssValueKeyword.NeswResize or
            CssValueKeyword.NwseResize or
            CssValueKeyword.ZoomIn or
            CssValueKeyword.ZoomOut or
            CssValueKeyword.WebkitGrab or
            CssValueKeyword.WebkitGrabbing or
            CssValueKeyword.WebkitZoomIn or
            CssValueKeyword.WebkitZoomOut;
    }

    private static int? FindKnownInteger(CssValue value)
    {
        var number = value switch
        {
            CssNumericValue numeric => numeric.Number,
            CssMathValue calculation => calculation.FindKnownNumber(),
            _ => null,
        };
        return number is null
            ? null
            : (int)double.Clamp(number.Value, int.MinValue, int.MaxValue);
    }
}
