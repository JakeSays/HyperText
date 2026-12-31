// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;

namespace HyperText.Style.Animations;

// Compares two styles of an element, and starts or stops its transitions. Neither style contains
// the effects of transitions.
internal sealed class StyleTransitions
{
    private readonly AnimationState _state;
    private readonly AnimationEffects _effects;
    private readonly ComputedStyle _earlierStyle;
    private readonly ComputedStyle _style;
    private readonly double _time;

    // Whether a new value can start a transition. Otherwise, only the ones that are running already
    // continue.
    private readonly bool _allowsStart;

    // How many parts a value between two others can have
    private readonly int _maximumLength;

    // The effects contain the properties that an animation changes. Transitions leave them alone.
    public StyleTransitions(
        AnimationState state,
        AnimationEffects effects,
        ComputedStyle earlierStyle,
        ComputedStyle style,
        double time,
        bool allowsStart,
        int maximumLength)
    {
        _maximumLength = maximumLength;
        _state = state;
        _effects = effects;
        _earlierStyle = earlierStyle;
        _style = style;
        _time = time;
        _allowsStart = allowsStart;
    }

    // The index is the place in the list of the property "transition-property".
    public void UpdateAll(int index, bool allowsDiscrete)
    {
        if (_style == _earlierStyle && _state.Transitions.Count == 0)
        {
            return;
        }

        var properties = allowsDiscrete
            ? AnimationProperties.All
            : AnimationProperties.Continuous;
        foreach (var property in properties)
        {
            Update(property, index, allowsDiscrete);
        }
    }

    public void Update(CssPropertyId property, int index, bool allowsDiscrete)
    {
        var key = new PropertyKey(property);
        if (_effects.Contains(key))
        {
            return;
        }

        var value = AnimatedValue.Create(_style, property);
        if (_state.Transitions.TryGetValue(key, out var runningTransition))
        {
            if (runningTransition.Second is not null && runningTransition.Second.IsEqual(value, property))
            {
                return;
            }

            _state.Transitions.Remove(key);
        }

        if (!_allowsStart)
        {
            return;
        }

        // A transition that is running starts again from its current place.
        var zoom = _style.EffectiveZoom;
        var interpolator = new PropertyInterpolator(property, _maximumLength, _style);
        var progress = 1.0;
        var earlierValue = AnimatedValue.Create(_earlierStyle, property);
        if (runningTransition is { First: { } first, Second: { } second })
        {
            progress = runningTransition.FindMoment(_time).Progress ?? 1;
            earlierValue = new AnimatedValue(interpolator.Interpolate(first.GetValue(property, zoom), second.GetValue(property, zoom), progress), zoom);
        }

        var isPossible = !earlierValue.IsEqual(value, property)
            && (allowsDiscrete || interpolator.CanInterpolate(earlierValue.GetValue(property, zoom), value.GetValue(property, zoom)));
        if (!isPossible)
        {
            return;
        }

        // The way back to the start is as long as the way that is finished already.
        var reversedValue = earlierValue;
        var reversedPart = 1.0;
        if (runningTransition is { ReversedValue: { } start, Second: { } end } && start.IsEqual(value, property))
        {
            reversedValue = end;
            reversedPart = double.Clamp((progress * runningTransition.ReversedPart) + 1 - runningTransition.ReversedPart, 0, 1);
        }

        if (CreateTiming(index, reversedPart) is { } timing)
        {
            var easing = MotionValues.GetEasing(_style.Motion.TransitionTimingFunction, index);
            _state.Transitions.Add(key, new RunningTransition(earlierValue, value, timing, easing, _time, reversedValue, reversedPart));
        }
    }

    public void UpdateCustom(string name, CustomPropertyInterpolator interpolator, int index, bool allowsDiscrete)
    {
        var key = new PropertyKey(name);
        if (_effects.Contains(key))
        {
            return;
        }

        var text = _style.CustomProperties.Find(name);
        if (_state.Transitions.TryGetValue(key, out var runningTransition))
        {
            if (runningTransition.SecondText?.Text == text?.Text)
            {
                return;
            }

            _state.Transitions.Remove(key);
        }

        var earlierText = runningTransition is null
            ? _earlierStyle.CustomProperties.Find(name)
            : interpolator.Interpolate(runningTransition.FirstText, runningTransition.SecondText, runningTransition.FindMoment(_time).Progress ?? 1);
        if (!_allowsStart || earlierText?.Text == text?.Text)
        {
            return;
        }

        if ((allowsDiscrete || interpolator.CanInterpolate(earlierText, text)) && CreateTiming(index, 1) is { } timing)
        {
            var easing = MotionValues.GetEasing(_style.Motion.TransitionTimingFunction, index);
            _state.Transitions.Add(key, new RunningTransition(earlierText, text, timing, easing, _time));
        }
    }

    // The result is null if the new value applies at once.
    private AnimationTiming? CreateTiming(int index, double part)
    {
        var delay = MotionValues.GetSeconds(_style.Motion.TransitionDelay, index);
        var duration = double.Max(MotionValues.GetSeconds(_style.Motion.TransitionDuration, index), 0);
        if (delay + duration <= 0)
        {
            return null;
        }

        var usedDelay = delay < 0
            ? delay * part
            : delay;
        return new AnimationTiming(usedDelay, duration * part, 1, CssValueKeyword.Normal, CssValueKeyword.Backwards);
    }
}
