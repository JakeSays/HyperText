// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Grids. The rows and the columns of a grid are its tracks.
internal sealed partial class CssValueReader
{
    // The sizes of all rows or columns, or a word such as "none".
    public CssValue? ReadGridTracks()
    {
        return PeekKeyword() switch
        {
            CssValueKeyword.None => ReadKeyword(CssValueKeyword.None),
            CssValueKeyword.Subgrid => ReadTrackList(TrackListKind.Subgrid),
            _ => ReadTrackList(TrackListKind.Template),
        };
    }

    // The sizes of the rows or columns that a grid creates for more content.
    public CssListValue? ReadGridAutomaticTracks()
    {
        return ReadTrackList(TrackListKind.Automatic);
    }

    // Reads rows as "'head head' 40px 'menu main'", followed by the columns after "/".
    public bool ReadGridRowsWithAreas(out CssValue? rows, out CssValue? columns, out CssValue? areas)
    {
        rows = null;
        columns = null;
        areas = null;
        var tracks = ImmutableArray.CreateBuilder<CssValue>();
        var areaBuilder = new CssGridAreaBuilder();
        do
        {
            if (ReadLineNames(false) is { } names)
            {
                // The line at the end of the last row is the same as the one at the start of this
                // row.
                if (tracks is [.., CssLineNamesValue lastNames])
                {
                    tracks[^1] = new CssLineNamesValue([.. lastNames.Names, .. names.Names]);
                }
                else
                {
                    tracks.Add(names);
                }
            }

            if (ReadString() is not { } row || !areaBuilder.AddRow(row.Text))
            {
                return false;
            }

            tracks.Add(ReadTrackSize() ?? CssKeywordValue.Create(CssValueKeyword.Auto));
            if (ReadLineNames(false) is { } endNames)
            {
                tracks.Add(endNames);
            }
        }
        while (!IsAtValueEnd() && !_stream.Peek().IsDelimiter('/'));

        columns = SkipSlash()
            ? ReadTrackList(TrackListKind.TemplateWithoutRepeat)
            : CssKeywordValue.Create(CssValueKeyword.None);
        rows = new CssListValue(CssListSeparator.Space, tracks.DrainToImmutable());
        areas = areaBuilder.Create();
        return columns is not null && IsAtValueEnd();
    }

    // Whether only "!important" can follow.
    public bool IsAtValueEnd()
    {
        return _stream.IsAtEnd || _stream.Peek().IsDelimiter('!');
    }

    // A line of the grid: its number, its name, or both. With "span", the numbers count from the
    // opposite side of the item.
    public CssValue? ReadGridLine()
    {
        if (ReadKeyword(CssValueKeyword.Auto) is { } automatic)
        {
            return automatic;
        }

        var start = _stream.Position;
        var span = ReadKeyword(CssValueKeyword.Span);
        ReadLineNumberAndName(CssNumberRange.PositiveInteger, out var count, out var name);
        span ??= ReadKeyword(CssValueKeyword.Span);
        if (span is not null && (count is not null || name is not null))
        {
            var isUsualCount = name is not null && FindKnownNumber(count) == 1;
            return isUsualCount
                ? CreateSpaceList(span, name)
                : CreateSpaceList(span, count, name);
        }

        _stream.Restore(start);
        ReadLineNumberAndName(CssNumberRange.Integer, out var number, out name);
        if (span is null && (number is not null || name is not null) && FindKnownNumber(number) != 0)
        {
            return CreateSpaceList(number, name);
        }

        _stream.Restore(start);
        return null;
    }

    private CssValue? ReadGridAutoFlow()
    {
        var direction = ReadKeyword(CssValueKeyword.Row, CssValueKeyword.Column);
        var dense = ReadKeyword(CssValueKeyword.Dense);
        direction ??= ReadKeyword(CssValueKeyword.Row, CssValueKeyword.Column);

        // The word "row" is the default, so "dense" can be alone.
        return dense is not null && direction is { Keyword: CssValueKeyword.Row }
            ? dense
            : CreateSpaceList(direction, dense);
    }

    private CssValue? ReadGridTemplateAreas()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        var builder = new CssGridAreaBuilder();
        while (ReadString() is { } row)
        {
            if (!builder.AddRow(row.Text))
            {
                return null;
            }
        }

        return builder.Create();
    }

    // The number and the name can be in any order.
    private void ReadLineNumberAndName(CssNumberRange range, out CssValue? number, out CssIdentifierValue? name)
    {
        number = ReadInteger(range);
        name = ReadLineName();
        number ??= ReadInteger(range);
    }

    private CssIdentifierValue? ReadLineName()
    {
        return PeekKeyword() is CssValueKeyword.Auto or CssValueKeyword.Span
            ? null
            : ReadIdentifier();
    }

    // Reads "[first second]". Empty brackets only have an effect in a grid that uses the lines of
    // the one around it.
    private CssLineNamesValue? ReadLineNames(bool allowsEmpty)
    {
        if (_stream.Peek().Kind is not CssTokenKind.LeftBracket)
        {
            return null;
        }

        var names = ImmutableArray.CreateBuilder<string>();
        using (var block = _stream.EnterTentativeBlock())
        {
            _stream.SkipWhiteSpace();
            while (ReadLineName() is { } name)
            {
                names.Add(name.Name);
            }

            if (!block.Complete())
            {
                return null;
            }
        }

        _stream.SkipWhiteSpace();
        return names.Count == 0 && !allowsEmpty
            ? null
            : new CssLineNamesValue(names.DrainToImmutable());
    }

    private bool AddLineNames(ImmutableArray<CssValue>.Builder values, bool allowsEmpty)
    {
        if (ReadLineNames(allowsEmpty) is not { } names)
        {
            return false;
        }

        values.Add(names);
        return true;
    }

    private CssListValue? ReadTrackList(TrackListKind kind)
    {
        var values = ImmutableArray.CreateBuilder<CssValue>();
        var isSubgrid = kind is TrackListKind.Subgrid;
        if (isSubgrid)
        {
            values.Add(ReadKeyword(CssValueKeyword.Subgrid)!);
        }

        var allowsNames = kind is not TrackListKind.Automatic;
        if (allowsNames)
        {
            AddLineNames(values, isSubgrid);
        }

        var hasAutomaticRepeat = false;
        var areAllFixed = true;
        do
        {
            if (PeekFunction() is CssValueKeyword.Repeat)
            {
                if (kind is TrackListKind.Automatic or TrackListKind.TemplateWithoutRepeat || ReadTrackRepeat(isSubgrid) is not { } repeat)
                {
                    return null;
                }

                var isAutomatic = repeat.Arguments[0] is CssKeywordValue;
                if (isAutomatic && hasAutomaticRepeat)
                {
                    return null;
                }

                hasAutomaticRepeat |= isAutomatic;
                areAllFixed &= AreFixedTracks(((CssListValue)repeat.Arguments[1]).Values);
                values.Add(repeat);
            }
            else if (ReadTrackSize() is { } size)
            {
                if (isSubgrid)
                {
                    return null;
                }

                areAllFixed &= AreFixedTracks([size]);
                values.Add(size);
            }
            else if (!isSubgrid)
            {
                return null;
            }

            // The number of repetitions depends on the space, so the size of all others has to be
            // known.
            if (hasAutomaticRepeat && !areAllFixed)
            {
                return null;
            }

            if (!allowsNames && _stream.Peek().Kind is CssTokenKind.LeftBracket)
            {
                return null;
            }

            var hasNames = AddLineNames(values, isSubgrid);
            if (isSubgrid && !hasNames && !IsAtTrackListEnd() && PeekFunction() is not CssValueKeyword.Repeat)
            {
                return null;
            }
        }
        while (!IsAtTrackListEnd());

        return new CssListValue(CssListSeparator.Space, values.DrainToImmutable());
    }

    private bool IsAtTrackListEnd()
    {
        return _stream.IsAtEnd || _stream.Peek().Kind is CssTokenKind.Delimiter;
    }

    // Reads "repeat(3, 10px 1fr)". The first argument is a number, "auto-fill" or "auto-fit".
    private CssFunctionValue? ReadTrackRepeat(bool isSubgrid)
    {
        return ReadFunction(ReadArguments);

        CssFunctionValue? ReadArguments()
        {
            CssValue? count = ReadKeyword(CssValueKeyword.AutoFill);
            if (!isSubgrid)
            {
                count ??= ReadKeyword(CssValueKeyword.AutoFit);
            }

            count ??= ReadPositiveInteger();
            if (count is null || !SkipComma())
            {
                return null;
            }

            var values = ImmutableArray.CreateBuilder<CssValue>();
            var hasNames = AddLineNames(values, isSubgrid);
            var trackCount = 0;
            while (!_stream.IsAtEnd)
            {
                if (isSubgrid)
                {
                    if (!hasNames || !AddLineNames(values, true))
                    {
                        return null;
                    }

                    continue;
                }

                if (ReadTrackSize() is not { } size)
                {
                    return null;
                }

                values.Add(size);
                trackCount++;
                AddLineNames(values, false);
            }

            var isEmpty = isSubgrid
                ? !hasNames
                : trackCount == 0;
            return isEmpty
                ? null
                : new CssFunctionValue(CssValueKeyword.Repeat, [count, new CssListValue(CssListSeparator.Space, values.DrainToImmutable())]);
        }
    }

    private CssValue? ReadTrackSize()
    {
        return PeekFunction() switch
        {
            CssValueKeyword.Minmax => ReadFunction(ReadLimits),
            CssValueKeyword.FitContent => ReadFunction(ReadFitContent),
            _ => ReadTrackBreadth(),
        };

        CssFunctionValue? ReadLimits()
        {
            return ReadTrackBreadth() is { } minimum
                && !IsFraction(minimum)
                && SkipComma()
                && ReadTrackBreadth() is { } maximum
                ? new CssFunctionValue(CssValueKeyword.Minmax, [minimum, maximum])
                : null;
        }

        CssFunctionValue? ReadFitContent()
        {
            return ReadLengthOrPercentage(CssNumberRange.NonNegative, true) is { } maximum
                ? new CssFunctionValue(CssValueKeyword.FitContent, [maximum])
                : null;
        }
    }

    // A length, a part of the free space such as "1fr", or a word for the size of the content.
    private CssValue? ReadTrackBreadth()
    {
        if (ReadKeyword(CssValueKeyword.Auto, CssValueKeyword.MinContent, CssValueKeyword.MaxContent) is { } keyword)
        {
            return keyword;
        }

        ref readonly var token = ref _stream.Peek();
        if (token.Kind is not CssTokenKind.Dimension || token.Unit is not CssUnit.Fraction)
        {
            return ReadLengthOrPercentage(CssNumberRange.NonNegative);
        }

        return token.Number < 0
            ? null
            : CreateNumber(CssUnit.Fraction);
    }

    // Whether the size of each track is known before the size of its content.
    private static bool AreFixedTracks(ImmutableArray<CssValue> values)
    {
        foreach (var value in values)
        {
            var isFixed = value switch
            {
                CssLineNamesValue => true,
                CssFunctionValue { Name: CssValueKeyword.Minmax, Arguments: [var minimum, var maximum] } => IsFixed(minimum) || IsFixed(maximum),
                _ => IsFixed(value),
            };
            if (!isFixed)
            {
                return false;
            }
        }

        return true;

        static bool IsFixed(CssValue breadth)
        {
            return breadth is not (CssKeywordValue or CssFunctionValue) && !IsFraction(breadth);
        }
    }

    private static bool IsFraction(CssValue value)
    {
        return value is CssNumericValue { Unit: CssUnit.Fraction };
    }

    // Where a list of tracks is, which decides about its syntax.
    private enum TrackListKind : byte
    {
        Automatic,
        Template,
        TemplateWithoutRepeat,
        Subgrid,
    }
}
