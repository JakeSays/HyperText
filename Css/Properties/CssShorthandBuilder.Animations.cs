// Copyright 2019 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Animations, transitions, and their timelines
internal sealed partial class CssShorthandBuilder
{
    // The shorthand resets these properties, but its text cannot contain them.
    private static readonly ImmutableArray<CssPropertyId> ResetAnimationProperties =
    [
        CssPropertyId.AnimationTimeline,
        CssPropertyId.AnimationRangeStart,
        CssPropertyId.AnimationRangeEnd,
    ];

    private CssListValue? BuildAnimations()
    {
        if (!HaveInitialValues(ResetAnimationProperties))
        {
            return null;
        }

        var names = ReadItems(CssPropertyId.AnimationName);
        var animations = ImmutableArray.CreateBuilder<CssValue>(names.Length);
        for (var i = 0; i < names.Length; i++)
        {
            animations.Add(BuildAnimation(names[i], i));
        }

        return JoinWithCommas(animations.MoveToImmutable());
    }

    private CssListValue BuildAnimation(CssValue name, int index)
    {
        var text = name switch
        {
            CssIdentifierValue identifier => identifier.Name,
            CssStringValue quotedName => quotedName.Text,
            _ => null,
        };
        var values = ImmutableArray.CreateBuilder<CssValue>();
        AddTimes(values, CssPropertyId.AnimationDuration, CssPropertyId.AnimationTimingFunction, CssPropertyId.AnimationDelay, index, text);
        AddUnlessInitial(values, CssPropertyId.AnimationIterationCount, index);
        AddUnlessInitial(values, CssPropertyId.AnimationDirection, index, text);
        AddUnlessInitial(values, CssPropertyId.AnimationFillMode, index, text);
        AddUnlessInitial(values, CssPropertyId.AnimationPlayState, index, text);
        if (text is not null || values.Count == 0)
        {
            values.Add(name);
        }

        return JoinWithSpaces(values.DrainToImmutable());
    }

    private CssListValue BuildTransitions()
    {
        var properties = ReadItems(CssPropertyId.TransitionProperty);
        var transitions = ImmutableArray.CreateBuilder<CssValue>(properties.Length);
        for (var i = 0; i < properties.Length; i++)
        {
            var values = ImmutableArray.CreateBuilder<CssValue>();
            AddUnlessInitial(values, CssPropertyId.TransitionProperty, i);
            AddTimes(values, CssPropertyId.TransitionDuration, CssPropertyId.TransitionTimingFunction, CssPropertyId.TransitionDelay, i);
            AddUnlessInitial(values, CssPropertyId.TransitionBehavior, i);
            if (values.Count == 0)
            {
                values.Add(properties[i]);
            }

            transitions.Add(JoinWithSpaces(values.DrainToImmutable()));
        }

        return JoinWithCommas(transitions.MoveToImmutable());
    }

    // The first time is the duration, and the second one the delay. A delay therefore needs a
    // duration before it.
    private void AddTimes(
        ImmutableArray<CssValue>.Builder values,
        CssPropertyId duration,
        CssPropertyId timing,
        CssPropertyId delay,
        int index,
        string? name = null)
    {
        var hasDelay = !IsInitialItem(delay, GetRepeated(ReadItems(delay), index));
        var computedDuration = GetRepeated(FindItems(_values.GetOriginalValue(duration)), index);
        if (hasDelay || !IsInitialItem(duration, computedDuration))
        {
            values.Add(GetRepeated(ReadItems(duration), index));
        }

        AddUnlessInitial(values, timing, index, name);
        if (hasDelay)
        {
            values.Add(GetRepeated(ReadItems(delay), index));
        }
    }

    // If the name of the animation is also a word of the property, the text has to contain both.
    // The first one then belongs to the property.
    private void AddUnlessInitial(ImmutableArray<CssValue>.Builder values, CssPropertyId property, int index, string? animationName = null)
    {
        var value = GetRepeated(ReadItems(property), index);
        if (!IsInitialItem(property, value) || (animationName is not null && IsKeywordName(property, animationName)))
        {
            values.Add(value);
        }
    }

    private static bool IsKeywordName(CssPropertyId property, string name)
    {
        return CssValueKeywords.Find(name.ToLowerInvariant()) is { } keyword && property switch
        {
            CssPropertyId.AnimationTimingFunction => keyword is
                CssValueKeyword.Linear or
                CssValueKeyword.Ease or
                CssValueKeyword.EaseIn or
                CssValueKeyword.EaseOut or
                CssValueKeyword.EaseInOut or
                CssValueKeyword.StepStart or
                CssValueKeyword.StepEnd,
            CssPropertyId.AnimationDirection => keyword is
                CssValueKeyword.Normal or
                CssValueKeyword.Reverse or
                CssValueKeyword.Alternate or
                CssValueKeyword.AlternateReverse,
            CssPropertyId.AnimationFillMode => keyword is
                CssValueKeyword.None or
                CssValueKeyword.Forwards or
                CssValueKeyword.Backwards or
                CssValueKeyword.Both,
            CssPropertyId.AnimationPlayState => keyword is
                CssValueKeyword.Running or
                CssValueKeyword.Paused,
            _ => throw new ArgumentOutOfRangeException(nameof(property), property, "The property does not have keywords in an animation."),
        };
    }

    private bool HaveInitialValues(ImmutableArray<CssPropertyId> properties)
    {
        foreach (var property in properties)
        {
            if (!CssValue.AreEqual(Read(property), _values.GetInitialValue(property)))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsInitialItem(CssPropertyId property, CssValue item)
    {
        return CssValue.AreEqual(item, FindItems(_values.GetInitialValue(property))[0]);
    }

    // The parts are the starts and the ends. The keyword is the end of a range that only has a
    // start.
    private static CssListValue? BuildRanges(ImmutableArray<CssValue> parts, CssValueKeyword usualEnd)
    {
        var starts = FindItems(parts[0]);
        var ends = FindItems(parts[1]);
        if (starts.Length != ends.Length)
        {
            return null;
        }

        var ranges = ImmutableArray.CreateBuilder<CssValue>(starts.Length);
        for (var i = 0; i < starts.Length; i++)
        {
            ranges.Add(BuildRange(starts[i], ends[i], usualEnd));
        }

        return JoinWithCommas(ranges.MoveToImmutable());
    }

    // If the end is missing, it is the end of the part of the timeline that the start belongs to.
    private static CssValue BuildRange(CssValue start, CssValue end, CssValueKeyword usualEnd)
    {
        const double FullPercentage = 100;
        var impliedEnd = FindRangeName(start) ?? usualEnd;
        var isFullPercentage = end is CssNumericValue { IsPercentage: true, Number: FullPercentage };
        if (IsKeyword(end, impliedEnd) || (isFullPercentage && impliedEnd is CssValueKeyword.Normal))
        {
            return start;
        }

        // A start such as "entry" would use the number of the end, so it needs a percentage. Chrome
        // returns such an ambiguous text.
        var needsPercentage = start is CssKeywordValue && FindRangeName(start) is not null && end is not (CssKeywordValue or CssListValue);
        return needsPercentage
            ? JoinWithSpaces([start, CssNumericValue.Create(0, CssUnit.Percentage), end])
            : JoinWithSpaces([start, end]);
    }

    // The part of the timeline, such as "entry" in "entry 10%"
    private static CssValueKeyword? FindRangeName(CssValue value)
    {
        var name = value is CssListValue { Values: [CssKeywordValue first, ..] }
            ? first
            : value as CssKeywordValue;
        return name is null or { Keyword: CssValueKeyword.Normal or CssValueKeyword.Auto }
            ? null
            : name.Keyword;
    }

    // The parts are the names, the axes, and for a view also the insets.
    private static CssListValue? BuildTimelines(ImmutableArray<CssValue> parts)
    {
        const int InsetIndex = 2;
        var names = FindItems(parts[0]);
        var axes = FindItems(parts[1]);
        var insets = parts.Length > InsetIndex
            ? FindItems(parts[InsetIndex])
            : [CssKeywordValue.Create(CssValueKeyword.Auto)];
        var hasUsualAxis = axes is [CssKeywordValue { Keyword: CssValueKeyword.Block }];
        var hasUsualInset = insets.Length == 1 && IsUsualInset(insets[0]);
        if ((!hasUsualAxis && axes.Length != names.Length) || (!hasUsualInset && insets.Length != names.Length))
        {
            return null;
        }

        var timelines = ImmutableArray.CreateBuilder<CssValue>(names.Length);
        for (var i = 0; i < names.Length; i++)
        {
            var values = ImmutableArray.CreateBuilder<CssValue>();
            values.Add(names[i]);
            var axis = GetRepeated(axes, i);
            if (!IsKeyword(axis, CssValueKeyword.Block))
            {
                values.Add(axis);
            }

            var inset = GetRepeated(insets, i);
            if (!IsUsualInset(inset))
            {
                values.Add(inset);
            }

            timelines.Add(JoinWithSpaces(values.DrainToImmutable()));
        }

        return JoinWithCommas(timelines.MoveToImmutable());
    }

    private static bool IsUsualInset(CssValue inset)
    {
        return inset is CssPairValue pair
            ? IsKeyword(pair.First, CssValueKeyword.Auto) && IsKeyword(pair.Second, CssValueKeyword.Auto)
            : IsKeyword(inset, CssValueKeyword.Auto);
    }

    private CssListValue BuildTimelineTriggers()
    {
        var names = ReadItems(CssPropertyId.TimelineTriggerName);
        var sources = ReadItems(CssPropertyId.TimelineTriggerSource);
        var activationStarts = ReadItems(CssPropertyId.TimelineTriggerActivationRangeStart);
        var activationEnds = ReadItems(CssPropertyId.TimelineTriggerActivationRangeEnd);
        var activeStarts = ReadItems(CssPropertyId.TimelineTriggerActiveRangeStart);
        var activeEnds = ReadItems(CssPropertyId.TimelineTriggerActiveRangeEnd);
        var triggers = ImmutableArray.CreateBuilder<CssValue>(names.Length);
        for (var i = 0; i < names.Length; i++)
        {
            var values = ImmutableArray.CreateBuilder<CssValue>();
            values.Add(names[i]);
            var source = GetRepeated(sources, i);
            if (!IsKeyword(source, CssValueKeyword.Auto))
            {
                values.Add(source);
            }

            var activationRange = BuildRange(GetRepeated(activationStarts, i), GetRepeated(activationEnds, i), CssValueKeyword.Normal);
            AddUnlessNormal(values, activationRange);
            var trigger = JoinWithSpaces(values.DrainToImmutable());
            var activeRange = BuildRange(GetRepeated(activeStarts, i), GetRepeated(activeEnds, i), CssValueKeyword.Auto);
            if (!IsKeyword(activeRange, CssValueKeyword.Auto))
            {
                trigger = JoinWithSlashes([trigger, activeRange]);
            }

            triggers.Add(trigger);
        }

        return JoinWithCommas(triggers.MoveToImmutable());
    }
}
