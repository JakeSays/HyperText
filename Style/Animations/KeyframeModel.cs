// Copyright 2013 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Linq;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Rules;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Style.Animations.Timelines;
using HyperText.Style.Values;

namespace HyperText.Style.Animations;

// The steps of an "@keyframes" rule for each property. The rule only contains some of the
// properties in each step.
internal sealed class KeyframeModel
{
    private const double FullPercentage = 100;

    // The steps are in the order of the time. There is always one for the start and one for the
    // end.
    public Dictionary<PropertyKey, List<PropertyKeyframe>> Properties { get; } = [];

    // The document or shadow root with the style sheet
    public ContainerNode? Tree { get; }

    // Whether the rule contains places such as "entry 25%", which depend on the timeline.
    public bool HasRangeNames { get; }

    // The easing and the composition are those of the element. A step can replace them. The
    // timeline and the range only matter for places such as "entry 25%". The clock does not have
    // such places, so its timeline is the empty one.
    public KeyframeModel(
        CssKeyframesRule rule,
        ContainerNode? tree,
        EasingFunction easing,
        CssValueKeyword composition,
        CssWritingDirection direction,
        TimelineState timeline = default,
        AnimationRange range = default)
    {
        Tree = tree;

        // Of several values for the same place, the last one counts.
        var framesByPlace = new Dictionary<PropertyKey, Dictionary<(CssValueKeyword? RangeName, double Percentage), PropertyKeyframe>>();
        foreach (var keyframe in rule.Keyframes)
        {
            foreach (var place in keyframe.Offsets)
            {
                HasRangeNames |= place.RangeName is not null;
                if (FindOffset(place, timeline, range) is { } offset)
                {
                    Add(framesByPlace, keyframe, place, offset, easing, composition, direction);
                }
            }
        }

        foreach (var (key, places) in framesByPlace)
        {
            // Two different places can be at the same time. The value then jumps from the first one
            // to the second one.
            var frames = places.Values.OrderBy(static frame => frame.Offset).ToList();
            if (frames[0].Offset > 0)
            {
                frames.Insert(0, new PropertyKeyframe(0, easing, CssValueKeyword.Replace, null));
            }

            if (frames[^1].Offset < 1)
            {
                frames.Add(new PropertyKeyframe(1, easing, CssValueKeyword.Replace, null));
            }

            Properties.Add(key, frames);
        }
    }

    // The step after the current progress, which is at least the second one. The progress is
    // between this step and the one before it.
    public static int FindNext(List<PropertyKeyframe> frames, double progress)
    {
        var index = 1;
        while (index < frames.Count - 1 && frames[index].Offset <= progress)
        {
            index++;
        }

        return index;
    }

    // The part of the time for a step. The result is null if the timeline does not have such a
    // place.
    private static double? FindOffset(CssKeyframeOffset place, TimelineState timeline, AnimationRange range)
    {
        if (place.RangeName is not { } name)
        {
            return place.Percentage / FullPercentage;
        }

        var start = range.FindStart(timeline);
        var length = range.FindEnd(timeline) - start;
        if (!timeline.IsActive || length == 0)
        {
            return null;
        }

        var boundary = new TimelineBoundary(name, StyleLength.CreatePercentage(place.Percentage));
        return (timeline.FindProgress(boundary) - start) / length;
    }

    private static void Add(
        Dictionary<PropertyKey, Dictionary<(CssValueKeyword? RangeName, double Percentage), PropertyKeyframe>> framesByPlace,
        CssKeyframeRule rule,
        CssKeyframeOffset place,
        double offset,
        EasingFunction easing,
        CssValueKeyword composition,
        CssWritingDirection direction)
    {
        foreach (var declaration in rule.Declarations)
        {
            switch (declaration.Property)
            {
                case CssPropertyId.AnimationTimingFunction:
                    easing = FindFirst(declaration.Value) is { } function
                        ? EasingFunction.Create(function)
                        : EasingFunction.Ease;
                    break;
                case CssPropertyId.AnimationComposition:
                    composition = (FindFirst(declaration.Value) as CssKeywordValue)?.Keyword ?? composition;
                    break;
                default:
                    break;
            }
        }

        foreach (var declaration in rule.Declarations)
        {
            if (FindKey(declaration, direction) is not { } key)
            {
                continue;
            }

            if (!framesByPlace.TryGetValue(key, out var frames))
            {
                frames = [];
                framesByPlace.Add(key, frames);
            }

            frames[(place.RangeName, place.Percentage)] = new PropertyKeyframe(offset, easing, composition, declaration);
        }
    }

    private static CssValue? FindFirst(CssValue value)
    {
        return (value as CssListValue)?.Values[0];
    }

    private static PropertyKey? FindKey(CssDeclaration declaration, CssWritingDirection direction)
    {
        if (declaration.CustomName is { } name)
        {
            return new PropertyKey(name);
        }

        if (!AnimationProperties.CanAnimate(declaration.Property))
        {
            return null;
        }

        return new PropertyKey(AnimationProperties.GetPhysicalProperty(declaration.Property, direction));
    }
}
