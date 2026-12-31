// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Animations, transitions and what starts them. Most of these properties have a list with an item
// for each animation.
internal sealed partial class CssValueReader
{
    // Reads one item of the property, for a shorthand that combines the items of several
    // properties. The result is null for the properties that the shorthand only resets.
    public CssValue? ReadAnimationItem(CssPropertyId property)
    {
        return property switch
        {
            CssPropertyId.AnimationDelay or CssPropertyId.TransitionDelay => ReadTime(CssNumberRange.All),
            CssPropertyId.AnimationDirection => ReadSingleAnimationDirection(),
            CssPropertyId.AnimationDuration => ReadSingleAnimationDuration(),
            CssPropertyId.AnimationFillMode => ReadSingleAnimationFillMode(),
            CssPropertyId.AnimationIterationCount => ReadSingleAnimationIterationCount(),
            CssPropertyId.AnimationName => ReadSingleAnimationName(),
            CssPropertyId.AnimationPlayState => ReadSingleAnimationPlayState(),
            CssPropertyId.AnimationTimingFunction or CssPropertyId.TransitionTimingFunction => ReadTimingFunction(),
            CssPropertyId.AnimationTimeline or CssPropertyId.AnimationRangeStart or CssPropertyId.AnimationRangeEnd => null,
            CssPropertyId.TransitionBehavior => ReadSingleTransitionBehavior(),
            CssPropertyId.TransitionDuration => ReadTime(CssNumberRange.NonNegative),
            CssPropertyId.TransitionProperty => ReadSingleTransitionProperty(),
            _ => throw new ArgumentOutOfRangeException(nameof(property), property, "The property does not belong to an animation."),
        };
    }

    // Several properties cannot contain the word "none".
    public static bool IsPropertyList(CssListValue list)
    {
        return list.Values.Length < 2 || !list.Values.Contains(CssKeywordValue.Create(CssValueKeyword.None));
    }

    // Reads "cover 10%" or a similar place in the time of an animation. A percentage that is the
    // usual one for the name is left out.
    public CssValue? ReadAnimationRange(double usualPercentage, bool allowsAuto)
    {
        var keyword = ReadKeyword(CssValueKeyword.Normal);
        if (allowsAuto)
        {
            keyword ??= ReadKeyword(CssValueKeyword.Auto);
        }

        if (keyword is not null)
        {
            return keyword;
        }

        var name = ReadTimelineRangeName();
        var offset = ReadLengthOrPercentage(CssNumberRange.All);
        return name is not null && IsPercentage(offset) && FindKnownNumber(offset) == usualPercentage
            ? name
            : CreateSpaceList(name, offset);
    }

    public CssValue? ReadTimeline()
    {
        return ReadKeyword(CssValueKeyword.None, CssValueKeyword.Auto)
            ?? (CssValue?)ReadDashedName()
            ?? ReadTimelineFunction();
    }

    public CssValue? ReadTimelineName()
    {
        return (CssValue?)ReadKeyword(CssValueKeyword.None) ?? ReadDashedName();
    }

    public CssKeywordValue? ReadTimelineAxis()
    {
        return ReadKeyword(CssValueKeyword.Block, CssValueKeyword.Inline, CssValueKeyword.X, CssValueKeyword.Y);
    }

    // The distances from the start and the end. A single one applies to both.
    public CssPairValue? ReadTimelineInset()
    {
        if (ReadSide() is not { } start)
        {
            return null;
        }

        var end = ReadSide() ?? start;
        return new CssPairValue(start, end);

        CssValue? ReadSide()
        {
            return ReadKeyword(CssValueKeyword.Auto) ?? ReadLengthOrPercentage(CssNumberRange.All);
        }
    }

    // A name that starts with "--"
    private CssIdentifierValue? ReadDashedName()
    {
        return ReadDashedIdentifier() is { } name
            ? new CssIdentifierValue(name)
            : null;
    }

    private CssValue? ReadDashedNames()
    {
        return (CssValue?)ReadKeyword(CssValueKeyword.None) ?? ReadCommaList(ReadDashedName);
    }

    // The names that only apply to an element and its content
    private CssValue? ReadNameScope()
    {
        return ReadKeyword(CssValueKeyword.All) ?? ReadDashedNames();
    }

    private CssValue? ReadAnimationComposition()
    {
        return ReadCommaList(() => ReadKeyword(CssValueKeyword.Replace, CssValueKeyword.Add, CssValueKeyword.Accumulate));
    }

    private CssValue? ReadTimeList()
    {
        return ReadCommaList(() => ReadTime(CssNumberRange.All));
    }

    private CssValue? ReadNonNegativeTimeList()
    {
        return ReadCommaList(() => ReadTime(CssNumberRange.NonNegative));
    }

    private CssValue? ReadAnimationDirection()
    {
        return ReadCommaList(ReadSingleAnimationDirection);
    }

    private CssKeywordValue? ReadSingleAnimationDirection()
    {
        return ReadKeyword(CssValueKeyword.Normal, CssValueKeyword.Alternate, CssValueKeyword.Reverse, CssValueKeyword.AlternateReverse);
    }

    private CssValue? ReadAnimationDuration()
    {
        return ReadCommaList(ReadSingleAnimationDuration);
    }

    private CssValue? ReadSingleAnimationDuration()
    {
        return ReadKeyword(CssValueKeyword.Auto) ?? ReadTime(CssNumberRange.NonNegative);
    }

    private CssValue? ReadAnimationFillMode()
    {
        return ReadCommaList(ReadSingleAnimationFillMode);
    }

    private CssKeywordValue? ReadSingleAnimationFillMode()
    {
        return ReadKeyword(CssValueKeyword.None, CssValueKeyword.Forwards, CssValueKeyword.Backwards, CssValueKeyword.Both);
    }

    private CssValue? ReadAnimationIterationCount()
    {
        return ReadCommaList(ReadSingleAnimationIterationCount);
    }

    private CssValue? ReadSingleAnimationIterationCount()
    {
        return ReadKeyword(CssValueKeyword.Infinite) ?? ReadNumber(CssNumberRange.NonNegative);
    }

    private CssValue? ReadAnimationName()
    {
        return ReadCommaList(ReadSingleAnimationName);
    }

    // The name can be a string. Only a string can be a word with another meaning, such as "none".
    private CssValue? ReadSingleAnimationName()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        if (ReadString() is not { } text)
        {
            return ReadIdentifier();
        }

        if (text.Text.Length == 0)
        {
            return null;
        }

        var isReserved = CssIdentifierRules.IsUniversalKeyword(text.Text)
            || text.Text.Equals("none", StringComparison.OrdinalIgnoreCase)
            || text.Text.Equals("default", StringComparison.OrdinalIgnoreCase);
        return isReserved
            ? text
            : new CssIdentifierValue(text.Text);
    }

    private CssValue? ReadAnimationPlayState()
    {
        return ReadCommaList(ReadSingleAnimationPlayState);
    }

    private CssKeywordValue? ReadSingleAnimationPlayState()
    {
        return ReadKeyword(CssValueKeyword.Running, CssValueKeyword.Paused);
    }

    private CssValue? ReadTimingFunctions()
    {
        return ReadCommaList(ReadTimingFunction);
    }

    // What happens to an animation when something else starts or ends it: "--name play pause".
    private CssValue? ReadAnimationTrigger()
    {
        return ReadCommaList(ReadSingleTrigger);

        CssValue? ReadSingleTrigger()
        {
            if (ReadKeyword(CssValueKeyword.None) is { } none)
            {
                return none;
            }

            return ReadDashedName() is { } name && ReadTriggerAction() is { } startAction
                ? CreateSpaceList(name, startAction, ReadTriggerAction())
                : null;
        }

        CssKeywordValue? ReadTriggerAction()
        {
            return ReadKeyword(
                CssValueKeyword.Play,
                CssValueKeyword.Pause,
                CssValueKeyword.Reset,
                CssValueKeyword.PlayOnce,
                CssValueKeyword.PlayAlternate,
                CssValueKeyword.PlayForwards,
                CssValueKeyword.PlayBackwards,
                CssValueKeyword.PlayPause,
                CssValueKeyword.Replay,
                CssValueKeyword.None);
        }
    }

    private CssValue? ReadRangeStart()
    {
        return ReadCommaList(() => ReadAnimationRange(0, false));
    }

    private CssValue? ReadRangeEnd()
    {
        return ReadCommaList(() => ReadAnimationRange(FullPercentage, false));
    }

    private CssValue? ReadRangeStartOrAuto()
    {
        return ReadCommaList(() => ReadAnimationRange(0, true));
    }

    private CssValue? ReadRangeEndOrAuto()
    {
        return ReadCommaList(() => ReadAnimationRange(FullPercentage, true));
    }

    private CssValue? ReadTimelines()
    {
        return ReadCommaList(ReadTimeline);
    }

    private CssValue? ReadTimelineNames()
    {
        return ReadCommaList(ReadTimelineName);
    }

    private CssValue? ReadTimelineAxes()
    {
        return ReadCommaList(ReadTimelineAxis);
    }

    private CssValue? ReadTimelineInsets()
    {
        return ReadCommaList(ReadTimelineInset);
    }

    // An animation can follow a box that scrolls, or the visible part of the element itself. The
    // arguments can be in any order, and the usual ones are left out.
    private CssFunctionValue? ReadTimelineFunction()
    {
        return PeekFunction() switch
        {
            CssValueKeyword.Scroll => ReadFunction(ReadScroll),
            CssValueKeyword.View => ReadFunction(ReadView),
            _ => null,
        };

        CssFunctionValue? ReadScroll()
        {
            var scroller = ReadScroller();
            var axis = ReadTimelineAxis();
            scroller ??= ReadScroller();
            if (scroller is { Keyword: CssValueKeyword.Nearest })
            {
                scroller = null;
            }

            return CreateFunction(CssValueKeyword.Scroll, scroller, SkipUsualAxis(axis));
        }

        CssKeywordValue? ReadScroller()
        {
            return ReadKeyword(CssValueKeyword.Root, CssValueKeyword.Nearest, CssValueKeyword.Self);
        }

        CssFunctionValue? ReadView()
        {
            var axis = ReadTimelineAxis();
            var inset = ReadTimelineInset();
            axis ??= ReadTimelineAxis();
            if (inset is { First: CssKeywordValue, Second: CssKeywordValue })
            {
                inset = null;
            }

            return CreateFunction(CssValueKeyword.View, SkipUsualAxis(axis), inset);
        }

        static CssKeywordValue? SkipUsualAxis(CssKeywordValue? axis)
        {
            return axis is { Keyword: CssValueKeyword.Block }
                ? null
                : axis;
        }
    }

    // Creates a function with all arguments that exist, and spaces between them.
    private static CssFunctionValue CreateFunction(CssValueKeyword name, params ReadOnlySpan<CssValue?> arguments)
    {
        var values = ImmutableArray.CreateBuilder<CssValue>(arguments.Length);
        foreach (var argument in arguments)
        {
            if (argument is not null)
            {
                values.Add(argument);
            }
        }

        return new CssFunctionValue(name, values.DrainToImmutable(), CssListSeparator.Space);
    }

    private CssValue? ReadTransitionBehaviors()
    {
        return ReadCommaList(ReadSingleTransitionBehavior);
    }

    private CssKeywordValue? ReadSingleTransitionBehavior()
    {
        return ReadKeyword(CssValueKeyword.Normal, CssValueKeyword.AllowDiscrete);
    }

    private CssListValue? ReadTransitionProperty()
    {
        return ReadCommaList(ReadSingleTransitionProperty) is { } list && IsPropertyList(list)
            ? list
            : null;
    }

    // The case only matters for an unknown property.
    private CssValue? ReadSingleTransitionProperty()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        if (ReadIdentifier() is not { } identifier)
        {
            return null;
        }

        var name = CssCharacters.ToLowercase(identifier.Name);
        return CssProperties.Find(name) is null or CssPropertyId.Custom
            ? identifier
            : new CssIdentifierValue(name);
    }

    // The names that keep a part of the page visible while the page changes
    private CssValue? ReadViewTransitionName()
    {
        return PeekKeyword() is CssValueKeyword.Auto
            ? null
            : (CssValue?)ReadKeyword(CssValueKeyword.None, CssValueKeyword.MatchElement) ?? ReadIdentifier();
    }

    private CssValue? ReadViewTransitionClass()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        var names = ImmutableArray.CreateBuilder<CssValue>();
        while (PeekKeyword() is not CssValueKeyword.None && ReadIdentifier() is { } name)
        {
            names.Add(name);
        }

        return CreateSpaceList([.. names]);
    }

    private CssValue? ReadViewTransitionGroup()
    {
        return (CssValue?)ReadKeyword(CssValueKeyword.Normal, CssValueKeyword.Nearest, CssValueKeyword.Contain) ?? ReadIdentifier();
    }

    private CssValue? ReadInterestDelay()
    {
        return ReadKeyword(CssValueKeyword.Normal) ?? ReadTime(CssNumberRange.NonNegative);
    }
}
