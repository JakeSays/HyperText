// Copyright 2013 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Style.Animations;

// Plays, pauses and reverses an animation. The rules are those of Web Animations. All times are in
// seconds.
internal sealed class AnimationPlayer
{
    // The time of the clock at which the animation was at its start, or will be there if it runs
    // backward
    private double _startTime;

    // How far the animation was when it was paused, or null if it is running
    private double? _pauseTime;

    public bool IsPaused => _pauseTime is not null;

    public bool IsReversed { get; private set; }

    // Whether the animation waits for its trigger. It is paused then.
    public bool IsWaiting { get; private set; }

    public AnimationPlayer(double clockTime, bool isWaiting)
    {
        _startTime = clockTime;
        IsWaiting = isWaiting;
        _pauseTime = isWaiting
            ? 0
            : null;
    }

    // The current time of the animation. It is not limited to its duration.
    public double FindTime(double clockTime)
    {
        if (_pauseTime is { } pauseTime)
        {
            return pauseTime;
        }

        return IsReversed
            ? _startTime - clockTime
            : clockTime - _startTime;
    }

    public bool IsFinished(double clockTime, double endTime)
    {
        if (IsPaused)
        {
            return false;
        }

        var time = FindTime(clockTime);
        return IsReversed
            ? time <= 0
            : time >= endTime;
    }

    public void Pause(double clockTime, double endTime)
    {
        _pauseTime = FindLimitedTime(clockTime, endTime);
    }

    // Continues at the current place, in the same direction or in the other one.
    public void Play(bool isReversed, double clockTime, double endTime)
    {
        var time = FindLimitedTime(clockTime, endTime);
        IsReversed = isReversed;
        IsWaiting = false;
        _pauseTime = null;
        Start(time, clockTime);
    }

    // Starts again. An endless animation cannot start at its end.
    public void Restart(double clockTime, double endTime)
    {
        if (IsReversed && !double.IsFinite(endTime))
        {
            return;
        }

        IsWaiting = false;
        _pauseTime = null;
        Start(FindFirstTime(endTime), clockTime);
    }

    // Returns to the start and waits for the trigger again.
    public void Reset(double endTime)
    {
        _pauseTime = FindFirstTime(endTime);
        IsWaiting = true;
    }

    // Changes the current time. The animation stays paused if it is.
    public void MoveTo(double time, double clockTime)
    {
        if (IsPaused)
        {
            _pauseTime = time;
        }
        else
        {
            Start(time, clockTime);
        }
    }

    private void Start(double time, double clockTime)
    {
        _startTime = IsReversed
            ? clockTime + time
            : clockTime - time;
    }

    // A finished animation stays at its end, so that it can go back from there at once.
    private double FindLimitedTime(double clockTime, double endTime)
    {
        var time = FindTime(clockTime);
        if (IsPaused)
        {
            return time;
        }

        return IsReversed
            ? double.Max(time, 0)
            : double.Min(time, endTime);
    }

    private double FindFirstTime(double endTime)
    {
        return IsReversed && double.IsFinite(endTime)
            ? endTime
            : 0;
    }
}
