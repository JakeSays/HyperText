// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Animations, transitions and timelines. Each of these shorthands is a list, and each property gets
// a list with the same number of items.
internal sealed partial class CssShorthandReader
{
    private const double RangeStartPercentage = 0;
    private const double RangeEndPercentage = 100;

    private bool ReadAnimation()
    {
        return ReadAnimationItems(out _);
    }

    private bool ReadTransition()
    {
        return ReadAnimationItems(out var lists) && Array.TrueForAll(lists, CssValueReader.IsPropertyList);
    }

    // The parts of an item can be in any order, because each of them only fits one property.
    private bool ReadAnimationItems(out CssListValue[] lists)
    {
        var properties = CssProperties.GetLonghands(_shorthand);
        var builders = CreateBuilders(properties.Length);
        lists = [];
        do
        {
            var values = new CssValue?[properties.Length];
            var hasAny = false;
            while (ReadNext(properties, values))
            {
                hasAny = true;
            }

            if (!hasAny)
            {
                return false;
            }

            for (var i = 0; i < values.Length; i++)
            {
                // The shorthand resets some properties, which only needs a single item.
                if (values[i] is not null || !IsResetOnly(properties[i]) || builders[i].Count == 0)
                {
                    builders[i].Add(values[i] ?? GetInitialItem(properties[i]));
                }
            }
        }
        while (_values.SkipComma());

        lists = AddLists(properties, builders);
        return true;
    }

    private bool ReadNext(ImmutableArray<CssPropertyId> properties, CssValue?[] values)
    {
        if (_stream.IsAtEnd || _stream.Peek().Kind is CssTokenKind.Comma)
        {
            return false;
        }

        // Any word can be the name of a property, so this first part of a transition is the last to
        // try.
        var firstIndex = _shorthand is CssPropertyId.Transition
            ? 1
            : 0;
        for (var i = 0; i < values.Length; i++)
        {
            var index = (firstIndex + i) % values.Length;
            if (values[index] is null)
            {
                values[index] = _values.ReadAnimationItem(properties[index]);
                if (values[index] is not null)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsResetOnly(CssPropertyId property)
    {
        return property is CssPropertyId.AnimationTimeline or CssPropertyId.AnimationRangeStart or CssPropertyId.AnimationRangeEnd;
    }

    private static CssValue GetInitialItem(CssPropertyId property)
    {
        var value = CssInitialValues.GetValue(property);
        return value is CssListValue { Values: [var item] }
            ? item
            : value;
    }

    private bool ReadAnimationRange()
    {
        return ReadAnimationRanges(false);
    }

    private bool ReadAnimationRangeOrAuto()
    {
        return ReadAnimationRanges(true);
    }

    private bool ReadAnimationRanges(bool allowsAuto)
    {
        var properties = CssProperties.GetLonghands(_shorthand);
        var builders = CreateBuilders(properties.Length);
        do
        {
            if (_values.ReadAnimationRange(RangeStartPercentage, allowsAuto) is not { } start)
            {
                return false;
            }

            var usualEnd = allowsAuto
                ? Automatic
                : Normal;
            builders[0].Add(start);
            builders[1].Add(_values.ReadAnimationRange(RangeEndPercentage, allowsAuto) ?? FindRangeName(start) ?? usualEnd);
        }
        while (_values.SkipComma());

        AddLists(properties, builders);
        return true;
    }

    // If only the start has a name such as "cover", the end is that of the same range.
    private static CssKeywordValue? FindRangeName(CssValue? start)
    {
        var name = start switch
        {
            CssKeywordValue keyword => keyword,
            CssListValue { Values: [CssKeywordValue keyword, ..] } => keyword,
            _ => null,
        };
        return name is { Keyword: CssValueKeyword.Normal or CssValueKeyword.Auto }
            ? null
            : name;
    }

    // Reads "--name inline 10px". The last part is only possible for a timeline that depends on the
    // visible part of an element.
    private bool ReadTimeline()
    {
        var properties = CssProperties.GetLonghands(_shorthand);
        var hasInset = properties.Contains(CssPropertyId.ViewTimelineInset);
        var builders = CreateBuilders(properties.Length);
        do
        {
            if (_values.ReadTimelineName() is not { } name)
            {
                return false;
            }

            var axis = _values.ReadTimelineAxis();
            builders[0].Add(name);
            if (hasInset)
            {
                var inset = _values.ReadTimelineInset() ?? new CssPairValue(Automatic, Automatic);
                axis ??= _values.ReadTimelineAxis();
                builders[2].Add(inset);
            }

            builders[1].Add(axis ?? CssKeywordValue.Create(CssValueKeyword.Block));
        }
        while (_values.SkipComma());

        AddLists(properties, builders);
        return true;
    }

    // Reads "--name view() contain / cover". All parts are optional, but they have a fixed order.
    private bool ReadTimelineTrigger()
    {
        var properties = CssProperties.GetLonghands(_shorthand);
        var builders = CreateBuilders(properties.Length);
        do
        {
            var name = _values.ReadTimelineName();
            var source = _values.ReadTimeline();
            var start = _values.ReadAnimationRange(RangeStartPercentage, false);
            var end = _values.ReadAnimationRange(RangeEndPercentage, false) ?? FindRangeName(start);
            CssValue? activeStart = null;
            CssValue? activeEnd = null;
            if (_values.SkipSlash())
            {
                activeStart = _values.ReadAnimationRange(RangeStartPercentage, true);
                if (activeStart is null)
                {
                    return false;
                }

                activeEnd = _values.ReadAnimationRange(RangeEndPercentage, true) ?? FindRangeName(activeStart);
            }

            ReadOnlySpan<CssValue?> values = [name, source, start, end, activeStart, activeEnd];
            for (var i = 0; i < values.Length; i++)
            {
                builders[i].Add(values[i] ?? GetInitialItem(properties[i]));
            }
        }
        while (_values.SkipComma());

        AddLists(properties, builders);
        return true;
    }

    private static ImmutableArray<CssValue>.Builder[] CreateBuilders(int count)
    {
        var builders = new ImmutableArray<CssValue>.Builder[count];
        for (var i = 0; i < count; i++)
        {
            builders[i] = ImmutableArray.CreateBuilder<CssValue>();
        }

        return builders;
    }

    private CssListValue[] AddLists(ImmutableArray<CssPropertyId> properties, ImmutableArray<CssValue>.Builder[] builders)
    {
        CssListValue[] lists = [.. builders.Select(static builder => new CssListValue(CssListSeparator.Comma, builder.DrainToImmutable()))];
        for (var i = 0; i < lists.Length; i++)
        {
            Add(properties[i], lists[i]);
        }

        return lists;
    }
}
