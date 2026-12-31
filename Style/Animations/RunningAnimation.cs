// Copyright 2013 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Rules;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Style.Animations.Timelines;

namespace HyperText.Style.Animations;

// An animation of an "@keyframes" rule on an element or a part of it. The clock moves it forward,
// or the scroll position.
internal sealed class RunningAnimation
{
    private readonly AnimationPlayer _player;

    // Whether the property "animation-play-state" pauses the animation. A trigger does not have any
    // effect then.
    private bool _isPausedByStyle;

    // What the last layout found out about the timeline. It is empty before the first one.
    private TimelineState _state;
    private AnimationRange _range;

    // The current time of a paused animation that follows a scroll position, where the unit is the
    // length of the timeline. It is null until the timeline has a position.
    private double? _pausedTime;

    // Which part of all repetitions has to be finished then, or null to use the position of the
    // timeline
    private double? _pausedProgress;

    // Which part of all repetitions the timeline had finished the last time
    private double _lastProgress;

    // Whether the animation followed the clock before its current timeline, which has never had a
    // position.
    private bool _lostClock;

    // What the trigger did the last time
    private TimelineTrigger? _trigger;
    private TriggerStatus _triggerStatus;
    private CssValueKeyword _triggerAction;

    private CssKeyframesRule? _rule;
    private ContainerNode? _tree;
    private CssValue? _easing;
    private CssValueKeyword _composition;
    private CssWritingDirection _direction;
    private KeyframeModel? _model;

    // The timeline and the range for the places of the current steps
    private TimelineState _modelState;
    private AnimationRange _modelRange;

    public string Name { get; }

    // How many animations in the list before this one have the same name
    public int NameIndex { get; }

    public AnimationTiming Timing { get; private set; }

    // What moves the animation forward, or null for the clock
    public TimelineReference? Timeline { get; private set; }

    // What starts and stops the animation, or null if it starts at once
    public TriggerReference? Trigger { get; private set; }

    // Whether the last layout can have an influence on the animation.
    public bool DependsOnLayout => Timeline is not null || Trigger is not null;

    public RunningAnimation(string name, int nameIndex, AnimationTiming timing, TimelineReference? timeline, TriggerReference? trigger, double time)
    {
        Name = name;
        NameIndex = nameIndex;
        Timing = timing;
        Timeline = timeline;
        Trigger = trigger;
        _player = new AnimationPlayer(time, trigger is not null);
    }

    // Uses the current properties of the element. A change of the duration, for example, does not
    // start the animation again.
    public void Change(
        AnimationTiming timing,
        TimelineReference? timeline,
        AnimationRange range,
        TriggerReference? trigger,
        bool isPaused,
        double time)
    {
        if (!Equals(timeline, Timeline))
        {
            ChangeTimeline(timing, timeline, time);
        }

        Timing = timing;
        _range = range;
        Trigger = trigger;
        if (isPaused != _isPausedByStyle)
        {
            _isPausedByStyle = isPaused;
            if (!isPaused)
            {
                Resume(time);
            }
            else if (!_player.IsPaused)
            {
                _player.Pause(time, timing.EndTime);
            }
        }

        if (trigger is null)
        {
            _trigger = null;
            if (_player.IsWaiting && !isPaused)
            {
                Play(_player.IsReversed, time);
            }
        }

        KeepPausedTime();
    }

    // The steps only have to be collected again if something about them has changed.
    public void ChangeModel(CssKeyframesRule rule, ContainerNode? tree, CssValue? easing, CssValueKeyword composition, CssWritingDirection direction)
    {
        var isUnchanged = _model is not null
            && _rule == rule
            && _easing == easing
            && _composition == composition
            && _direction.Equals(direction);
        if (!isUnchanged)
        {
            _rule = rule;
            _tree = tree;
            _easing = easing;
            _composition = composition;
            _direction = direction;
            _model = null;
        }

        UpdateModel();
    }

    // Stores what the layout found out about the timeline. The result is true if the animation can
    // look different because of it.
    public bool ChangeState(TimelineState state)
    {
        if (state == _state)
        {
            return false;
        }

        _state = state;
        _lostClock &= !state.IsActive;
        KeepPausedTime();
        UpdateModel();
        return true;
    }

    // Does what the trigger demands after a layout. The trigger is null if there is none with the
    // name. The result is true if the animation can look different because of it.
    public bool FollowTrigger(TimelineTrigger? trigger, double time)
    {
        var status = trigger?.Status ?? TriggerStatus.Idle;
        var action = status switch
        {
            TriggerStatus.Idle => CssValueKeyword.None,
            TriggerStatus.Inside => Trigger!.FirstAction,
            TriggerStatus.Outside => Trigger!.SecondAction,
            _ => throw new ArgumentException("The status of the trigger is not defined.", nameof(trigger)),
        };
        if (trigger == _trigger && status == _triggerStatus && action == _triggerAction)
        {
            return false;
        }

        _trigger = trigger;
        _triggerStatus = status;
        _triggerAction = action;
        if (action is CssValueKeyword.None || _isPausedByStyle)
        {
            return false;
        }

        Perform(action, time);
        KeepPausedTime();
        return true;
    }

    // If animations are switched off, each of them is finished at once, and endless ones do not
    // have any effect. The layout then decides about the position of the others.
    public AnimationMoment FindMoment(double time, bool isFinished)
    {
        if (Timeline is not null)
        {
            return FindTimelineMoment();
        }

        if (isFinished)
        {
            return FindFinishedMoment();
        }

        var currentTime = _player.FindTime(time);
        var moment = Timing.FindMoment(currentTime, FindExcludedEdges());
        if (_player.IsPaused)
        {
            return new AnimationMoment(moment.Progress, moment.IsBefore, null);
        }

        return _player.IsReversed
            ? new AnimationMoment(moment.Progress, moment.IsBefore, Timing.FindReversedWait(currentTime))
            : moment;
    }

    public void AddEffects(AnimationMoment moment, AnimationEffects effects)
    {
        if (moment.Progress is not { } progress || _model is null)
        {
            return;
        }

        foreach (var (property, frames) in _model.Properties)
        {
            effects.Add(property, CreateEffect(frames, progress));
        }
    }

    private KeyframeEffect CreateEffect(List<PropertyKeyframe> frames, double progress)
    {
        var index = KeyframeModel.FindNext(frames, progress);
        var first = frames[index - 1];
        var second = frames[index];
        var length = second.Offset - first.Offset;
        var place = length > 0
            ? (progress - first.Offset) / length
            : 1;
        return new KeyframeEffect(first, second, first.Easing.Evaluate(place), _model!.Tree);
    }

    // The steps can contain places that depend on the timeline.
    private void UpdateModel()
    {
        if (_rule is null)
        {
            return;
        }

        var isOutdated = _model is null || (_model.HasRangeNames && (!_state.HasSameRange(_modelState) || _range != _modelRange));
        if (!isOutdated)
        {
            return;
        }

        var function = _easing is null
            ? EasingFunction.Ease
            : EasingFunction.Create(_easing);
        _model = new KeyframeModel(_rule, _tree, function, _composition, _direction, _state, _range);
        _modelState = _state;
        _modelRange = _range;
    }

    // The part of the animation that is finished stays the same, as far as this is possible. A
    // running animation always follows its new timeline.
    private void ChangeTimeline(AnimationTiming timing, TimelineReference? timeline, double time)
    {
        var progress = _lastProgress;
        if (Timeline is null)
        {
            var end = Timing.EndTime;
            progress = end > 0 && double.IsFinite(end)
                ? _player.FindTime(time) / end
                : 0;
        }

        if (timeline is null)
        {
            // An endless animation starts again.
            var place = double.IsFinite(timing.EndTime)
                ? progress * timing.EndTime
                : 0;
            _player.MoveTo(place, time);
        }

        _pausedTime = null;
        _pausedProgress = _player.IsPaused && timeline is not null
            ? progress
            : null;
        _lastProgress = progress;
        _lostClock = Timeline is null && !_player.IsPaused;
        _state = default;
        Timeline = timeline;
    }

    private AnimationMoment FindFinishedMoment()
    {
        if (Trigger is { PlaysToEnd: false })
        {
            var firstMoment = Timing.FindMoment(0, PhaseEdges.Start | PhaseEdges.End);
            return new AnimationMoment(firstMoment.Progress, firstMoment.IsBefore, null);
        }

        return Timing.IsInfinite
            ? new AnimationMoment(null, false, null)
            : Timing.FindMoment(double.MaxValue);
    }

    private AnimationMoment FindTimelineMoment()
    {
        if (_state.IsMissing)
        {
            // The animation stands still, usually at its start. If it followed the clock before, it
            // does not have a time anymore.
            var end = Timing.EndTime;
            var frozenTime = double.IsFinite(end)
                ? _lastProgress * end
                : 0;
            var frozenMoment = Timing.FindMoment(frozenTime, FindExcludedEdges());
            var frozenProgress = _lostClock
                ? null
                : frozenMoment.Progress;
            return new AnimationMoment(frozenProgress, frozenMoment.IsBefore, null);
        }

        if (!_state.IsActive)
        {
            return new AnimationMoment(null, false, null);
        }

        var timing = CreateProportionalTiming();
        var time = _pausedTime ?? FindLimitedTimelineTime(timing);
        _lastProgress = timing.EndTime > 0
            ? time / timing.EndTime
            : 0;
        var moment = timing.FindMoment(time, FindExcludedEdges(timing.EndDelay));
        return new AnimationMoment(moment.Progress, moment.IsBefore, null);
    }

    private AnimationTiming CreateProportionalTiming()
    {
        return Timing.CreateProportional(double.Max(_range.FindEnd(_state) - _range.FindStart(_state), 0));
    }

    // The current time, where the unit is the length of the timeline
    private double FindTimelineTime()
    {
        return _player.IsReversed
            ? _range.FindEnd(_state) - _state.Progress
            : _state.Progress - _range.FindStart(_state);
    }

    // A finished animation stays at its end.
    private double FindLimitedTimelineTime(AnimationTiming timing)
    {
        var time = FindTimelineTime();
        return _player.IsReversed
            ? double.Max(time, 0)
            : double.Min(time, timing.EndTime);
    }

    // At the last scroll position, the animation still has its last value, because the user cannot
    // scroll any further.
    private PhaseEdges FindExcludedEdges(double endDelay = 0)
    {
        if (_player.IsWaiting)
        {
            return PhaseEdges.Start | PhaseEdges.End;
        }

        if (_player.IsReversed)
        {
            return _state.IsActive && Timing.Delay <= 0 && _state.IsAtFirstPosition(_range.FindStart(_state))
                ? PhaseEdges.None
                : PhaseEdges.Start;
        }

        return _state.IsActive && endDelay <= 0 && _state.IsAtLastPosition(_range.FindEnd(_state))
            ? PhaseEdges.None
            : PhaseEdges.End;
    }

    // An animation that is paused from the start gets its place when the timeline has a position
    // for the first time.
    private void KeepPausedTime()
    {
        if (!_player.IsPaused || Timeline is null)
        {
            _pausedTime = null;
            _pausedProgress = null;
            return;
        }

        if (_pausedTime is not null || !_state.IsActive)
        {
            return;
        }

        _pausedTime = _pausedProgress is { } progress
            ? progress * CreateProportionalTiming().EndTime
            : FindTimelineTime();
        _pausedProgress = null;
    }

    private void Perform(CssValueKeyword action, double time)
    {
        switch (action)
        {
            case CssValueKeyword.Play:
                Play(_player.IsReversed, time);
                break;
            case CssValueKeyword.PlayForwards:
                Play(false, time);
                break;
            case CssValueKeyword.PlayBackwards:
                Play(true, time);
                break;
            case CssValueKeyword.PlayAlternate:
                Play(!_player.IsWaiting && !_player.IsReversed, time);
                break;
            case CssValueKeyword.PlayOnce:
                if (!IsFinished(time))
                {
                    Play(_player.IsReversed, time);
                }

                break;
            case CssValueKeyword.PlayPause:
                if (_player.IsPaused || IsFinished(time))
                {
                    Play(_player.IsReversed, time);
                }
                else
                {
                    _player.Pause(time, Timing.EndTime);
                }

                break;
            case CssValueKeyword.Pause:
                if (!_player.IsPaused && !IsFinished(time))
                {
                    _player.Pause(time, Timing.EndTime);
                }

                break;
            case CssValueKeyword.Replay:
                _player.Restart(time, Timing.EndTime);
                break;
            case CssValueKeyword.Reset:
                _player.Reset(Timing.EndTime);
                _pausedTime = null;
                _pausedProgress = _player.IsReversed
                    ? 1
                    : 0;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, "The word does not describe an action of a trigger.");
        }
    }

    private void Play(bool isReversed, double time)
    {
        _player.Play(isReversed, time, Timing.EndTime);
        _pausedTime = null;
        _pausedProgress = null;
    }

    // An animation that waits for its trigger does not start because of the style.
    private void Resume(double time)
    {
        if (!_player.IsWaiting && _player.IsPaused)
        {
            Play(_player.IsReversed, time);
        }
    }

    private bool IsFinished(double time)
    {
        if (Timeline is null)
        {
            return _player.IsFinished(time, Timing.EndTime);
        }

        if (_player.IsPaused || !_state.IsActive)
        {
            return false;
        }

        var currentTime = FindTimelineTime();
        return _player.IsReversed
            ? currentTime <= 0
            : currentTime >= CreateProportionalTiming().EndTime;
    }
}
