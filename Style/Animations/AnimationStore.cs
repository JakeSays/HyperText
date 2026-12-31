// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Animations.Timelines;
using HyperText.Style.Rules;

namespace HyperText.Style.Animations;

// All animations and transitions of a document. The style engine calls this class for each new
// style, and applies the effects that it returns.
internal sealed class AnimationStore
{
    private readonly Dictionary<StyleTarget, AnimationState> _states = [];
    private readonly CssParserContext _parserContext;
    private readonly StyleOptions _options;

    // What starts animations at certain scroll positions
    private readonly TriggerStore _triggers = new();

    // The seconds since the start of the page. All styles of a frame belong to the same moment.
    private double _time;

    // How often the layout has changed the position of a timeline in the current frame
    private int _positionChangeCount;

    // Whether the document does not contain any animation, not even a finished one.
    public bool IsEmpty => _states.Count == 0;

    // Whether the scroll position or the last layout has an influence on an animation.
    public bool DependsOnLayout
    {
        get
        {
            foreach (var state in _states.Values)
            {
                if (state.DependsOnLayout)
                {
                    return true;
                }
            }

            return false;
        }
    }

    // Returns the seconds since the start of the page. If the clock is null, all animations are
    // finished from the start.
    public Func<double>? Clock { get; set; }

    // The largest number of repetitions, or null if the style sheet decides.
    public int? MaximumIterationCount { get; set; }

    // Whether a new value can start a transition. This is not the case if a style sheet arrives
    // later than the document, for example.
    public bool AllowsTransitions { get; set; } = true;

    public AnimationStore(CssParserContext parserContext, StyleOptions options)
    {
        _parserContext = parserContext;
        _options = options;
    }

    public void UpdateTime()
    {
        _time = Clock?.Invoke() ?? _time;
        _positionChangeCount = 0;
    }

    // Removes all animations, so that they start again with the next styles.
    public void Clear()
    {
        _states.Clear();
    }

    // Whether the style can lead to an animation or a transition.
    public static bool HasMotion(ComputedStyle style)
    {
        return style.Motion != ComputedStyle.Initial.Motion;
    }

    // Finds out what changes the element at the current time. The first style does not contain any
    // animation. The second one is the same, but its parent does not have transitions either. The
    // last one is the second one from the frame before, or null if the element is new. Within a
    // frame, the element can get another style because of the layout. Everything that the first one
    // started does not count then.
    public AnimationEffects? Update(
        StyleTarget target,
        ComputedStyle style,
        ComputedStyle finalStyle,
        ComputedStyle? earlierStyle,
        bool wasDisplayed,
        bool isRepeated,
        StyleRules rules)
    {
        if (!_states.TryGetValue(target, out var state))
        {
            if (!HasMotion(style))
            {
                return null;
            }

            state = new AnimationState();
        }

        // Too many animations would block the application. The others are finished at once.
        var isExcluded = Clock is not null && _states.Count >= _options.MaximumAnimatedElementCount && !_states.ContainsKey(target);
        var isFinished = Clock is null || isExcluded;
        state.Start(isRepeated);
        UpdateAnimations(state, style, wasDisplayed, rules);
        var effects = new AnimationEffects();
        double? wait = null;
        foreach (var animation in state.Animations)
        {
            var moment = animation.FindMoment(_time, isFinished);
            animation.AddEffects(moment, effects);
            wait = FindShorter(wait, moment.RemainingWait);
        }

        if (!isFinished && earlierStyle is not null)
        {
            UpdateTransitions(state, effects, earlierStyle, finalStyle, rules);
        }
        else
        {
            state.Transitions.Clear();
        }

        foreach (var (property, transition) in state.Transitions.ToArray())
        {
            var moment = transition.FindMoment(_time);
            if (moment.Progress is not { } progress)
            {
                state.Transitions.Remove(property);
                continue;
            }

            effects.Add(property, transition.CreateEffect(progress));
            wait = FindShorter(wait, moment.RemainingWait);
        }

        state.Effects = effects.IsEmpty
            ? null
            : effects;
        state.Time = _time;
        state.HasNewPosition = false;
        state.NextTime = isFinished || wait is null
            ? null
            : _time + wait;
        if (state.IsEmpty)
        {
            _states.Remove(target);
        }
        else if (!isExcluded)
        {
            _states[target] = state;
        }

        return state.Effects;
    }

    // The effects from the last update, or null if there are none
    public AnimationEffects? FindEffects(StyleTarget target)
    {
        return _states.GetValueOrDefault(target)?.Effects;
    }

    // Everything that looks different now than in the last frame
    public List<StyleTarget> FindOutdated()
    {
        var targets = new List<StyleTarget>();
        foreach (var target in _states.Keys)
        {
            if (IsOutdated(target))
            {
                targets.Add(target);
            }
        }

        return targets;
    }

    public bool IsOutdated(StyleTarget target)
    {
        return _states.TryGetValue(target, out var state)
            && (state.HasNewPosition || (state.Time < _time && state.NextTime <= _time));
    }

    // Reads the positions of all timelines after a layout, and starts the animations whose triggers
    // are in their range now. The result is true if other styles are necessary because of them, and
    // another layout.
    public bool UpdateTimelines(Func<ScrollTimeline, TimelineState> measure)
    {
        // An animation can change the length of its own timeline, which would never end. So only
        // two results count in a frame, as in the CSS standard, and the page continues to change
        // with the next one.
        const int MaximumPositionChangeCount = 2;
        var reader = new TimelineReader(measure);
        _triggers.Update(reader);
        var hasChanged = false;
        foreach (var (target, state) in _states)
        {
            foreach (var animation in state.Animations)
            {
                if (animation.Timeline is { } timeline)
                {
                    state.HasNewPosition |= animation.ChangeState(reader.Read(target, timeline));
                }

                if (animation.Trigger is { } trigger)
                {
                    state.HasNewPosition |= animation.FollowTrigger(_triggers.Find(target, trigger.Name), _time);
                }
            }

            hasChanged |= state.HasNewPosition;
        }

        if (hasChanged)
        {
            _positionChangeCount++;
        }

        return hasChanged && _positionChangeCount <= MaximumPositionChangeCount;
    }

    // Removes everything that belongs to elements that are not displayed anymore.
    public void RemoveHidden()
    {
        if (_states.Count == 0)
        {
            return;
        }

        foreach (var target in _states.Keys.ToArray())
        {
            var isDisplayed = target.Element is { IsConnected: true, RenderingData: ElementStyle { Style.Box.Display.IsNone: false } };
            if (!isDisplayed)
            {
                _states.Remove(target);
            }
        }
    }

    // When something changes again, in seconds of the clock. The time is not in the future while an
    // animation runs, and it is null if there is nothing to wait for.
    public double? FindNextTime()
    {
        double? time = null;
        foreach (var state in _states.Values)
        {
            var nextTime = state.HasNewPosition && Clock is not null
                ? _time
                : state.NextTime;
            time = FindShorter(time, nextTime);
        }

        return time;
    }

    private static double? FindShorter(double? first, double? second)
    {
        return first is null || second < first
            ? second ?? first
            : first;
    }

    // An animation with the same name continues, even if its place in the list or its duration
    // changes.
    private void UpdateAnimations(AnimationState state, ComputedStyle style, bool wasDisplayed, StyleRules rules)
    {
        var motion = style.Motion;
        var earlierAnimations = state.Animations.ToArray();
        state.Animations.Clear();
        var count = style.Box.Display.IsNone && !wasDisplayed
            ? 0
            : MotionValues.GetCount(motion.AnimationName);
        var names = new List<string>();
        for (var i = 0; i < count; i++)
        {
            var name = MotionValues.FindItem(motion.AnimationName, i) switch
            {
                CssIdentifierValue identifier => identifier.Name,
                CssStringValue text => text.Text,
                _ => null,
            };
            if (name is null)
            {
                continue;
            }

            var nameIndex = names.Count(other => other == name);
            names.Add(name);
            var tree = style.AnimationTree;
            if (rules.FindAnimation(name, ref tree) is not { } rule)
            {
                continue;
            }

            var timeline = TimelineReference.Create(MotionValues.FindItem(motion.AnimationTimeline, i));
            var trigger = TriggerReference.Create(MotionValues.FindItem(motion.AnimationTrigger, i));
            var timing = CreateTiming(motion, i, timeline is not null);
            var animation = earlierAnimations.FirstOrDefault(other => other.Name == name && other.NameIndex == nameIndex)
                ?? new RunningAnimation(name, nameIndex, timing, timeline, trigger, _time);
            var isPaused = MotionValues.GetKeyword(motion.AnimationPlayState, i, CssValueKeyword.Running) is CssValueKeyword.Paused;
            animation.Change(timing, timeline, AnimationRange.Create(motion, i), trigger, isPaused, _time);
            animation.ChangeModel(
                rule,
                tree,
                MotionValues.FindItem(motion.AnimationTimingFunction, i),
                MotionValues.GetKeyword(motion.AnimationComposition, i, CssValueKeyword.Replace),
                style.Direction);
            state.Animations.Add(animation);
        }
    }

    // The number of repetitions is only limited for animations that move on their own.
    private AnimationTiming CreateTiming(MotionStyleGroup motion, int index, bool hasTimeline)
    {
        var count = MotionValues.GetCount(motion.AnimationIterationCount, index);
        if (MaximumIterationCount is { } maximumCount && !hasTimeline)
        {
            count = double.Min(count, maximumCount);
        }

        return new AnimationTiming(
            MotionValues.GetSeconds(motion.AnimationDelay, index),
            double.Max(MotionValues.GetSeconds(motion.AnimationDuration, index), 0),
            count,
            MotionValues.GetKeyword(motion.AnimationDirection, index, CssValueKeyword.Normal),
            MotionValues.GetKeyword(motion.AnimationFillMode, index, CssValueKeyword.None),
            MotionValues.FindItem(motion.AnimationDuration, index) is null or CssKeywordValue { Keyword: CssValueKeyword.Auto });
    }

    // Starts a transition for each property that the style lists, and that has another value than
    // before.
    private void UpdateTransitions(AnimationState state, AnimationEffects effects, ComputedStyle earlierStyle, ComputedStyle style, StyleRules rules)
    {
        var motion = style.Motion;
        var count = MotionValues.GetCount(motion.TransitionProperty);
        if (count == 0 && !HasTime(motion))
        {
            // The initial value stands for transitions of all properties with a duration of zero.
            state.Transitions.Clear();
            return;
        }

        var change = new StyleTransitions(state, effects, earlierStyle, style, _time, AllowsTransitions, _options.MaximumInterpolatedPartCount);
        var listedProperties = new HashSet<PropertyKey>();
        var includesAll = false;
        for (var i = 0; i < int.Max(count, 1); i++)
        {
            var allowsDiscrete = MotionValues.GetKeyword(motion.TransitionBehavior, i, CssValueKeyword.Normal) is CssValueKeyword.AllowDiscrete;
            switch (MotionValues.FindItem(motion.TransitionProperty, i))
            {
                case CssIdentifierValue { Name: var name } when CssIdentifierRules.IsCustomProperty(name):
                    listedProperties.Add(new PropertyKey(name));
                    var type = rules.Definitions.FindProperty(name)?.Syntax ?? CssSyntax.Universal;
                    change.UpdateCustom(name, new CustomPropertyInterpolator(type, _parserContext, _options.MaximumInterpolatedPartCount), i, allowsDiscrete);
                    break;
                case CssIdentifierValue { Name: var name } when CssProperties.Find(name) is { } property and not CssPropertyId.All:
                    foreach (var longhand in FindLonghands(property))
                    {
                        if (AnimationProperties.CanAnimate(longhand))
                        {
                            var target = AnimationProperties.GetPhysicalProperty(longhand, style.Direction);
                            listedProperties.Add(new PropertyKey(target));
                            change.Update(target, i, allowsDiscrete);
                        }
                    }

                    break;
                case null:
                case CssIdentifierValue { Name: "all" }:
                    includesAll = true;
                    change.UpdateAll(i, allowsDiscrete);
                    break;
                default:
                    // The word "none", or a property that does not exist
                    break;
            }
        }

        if (includesAll)
        {
            return;
        }

        foreach (var property in state.Transitions.Keys.ToArray())
        {
            if (!listedProperties.Contains(property))
            {
                state.Transitions.Remove(property);
            }
        }
    }

    private static bool HasTime(MotionStyleGroup motion)
    {
        return motion.TransitionDuration is CssListValue || motion.TransitionDelay is CssListValue;
    }

    private static IEnumerable<CssPropertyId> FindLonghands(CssPropertyId property)
    {
        return CssProperties.IsShorthand(property)
            ? CssProperties.GetLonghands(property)
            : [property];
    }
}
