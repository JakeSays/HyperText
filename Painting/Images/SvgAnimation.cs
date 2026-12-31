using System;
using System.Diagnostics;

namespace HyperText.Painting.Images;

// Plays everything that moves in an SVG file: the animations of its style sheets, and the animated
// images in it. The file has a time of its own, which only passes while the user sees the image.
internal sealed class SvgAnimation : ImageAnimation
{
    // The time between two pictures of a usual screen
    private static readonly TimeSpan FrameTime = TimeSpan.FromMilliseconds(16);

    // A picture that arrives late does not stop the time, but an image outside of the window does.
    private static readonly TimeSpan MaximumDelay = TimeSpan.FromMilliseconds(100);

    private readonly SvgFile _file;

    // When the time of the file was the current one, or null while it stands still
    private TimeSpan? _lastUpdate;

    // Whether the image was not on the screen at the last update.
    private bool _wasHidden;

    // Whether the user has started or stopped this image, or null if the settings decide.
    private bool? _userChoice;

    public bool HasUserChoice => _userChoice is not null;

    // The seconds since the start of the animations in the file
    public double Time { get; private set; }

    public SvgAnimation(SvgFile file)
    {
        _file = file;
    }

    // The user sees one of the drawings or images in the file again.
    public void Resume()
    {
        NotifyAppeared();
    }

    public override bool Update(TimeSpan now, bool playsAutomatically, int? loopCount)
    {
        NextUpdate = null;
        var hasChanged = false;
        foreach (var image in _file.FindInnerAnimations())
        {
            hasChanged |= image.Update(now, playsAutomatically, loopCount);
            Wait(image.NextUpdate);
        }

        return hasChanged | UpdateDrawings(now, _userChoice ?? playsAutomatically);
    }

    public override bool IsPlaying(bool playsAutomatically, int? loopCount)
    {
        if ((_userChoice ?? playsAutomatically) && _file.FindNextTime() is not null)
        {
            return true;
        }

        foreach (var image in _file.FindInnerAnimations())
        {
            if (image.IsPlaying(playsAutomatically, loopCount))
            {
                return true;
            }
        }

        return false;
    }

    public override bool Choose(bool isPlaying, int? loopCount)
    {
        var hasChanged = false;
        foreach (var image in _file.FindInnerAnimations())
        {
            hasChanged |= image.Choose(isPlaying, loopCount);
        }

        _userChoice = isPlaying;
        _lastUpdate = null;
        if (!isPlaying || _file.FindNextTime() is not null)
        {
            return hasChanged;
        }

        // The animations are finished, or they did not run at all until now.
        Time = 0;
        _file.RestartAnimations();
        return true;
    }

    public override void ForgetUserChoice()
    {
        foreach (var image in _file.FindInnerAnimations())
        {
            image.ForgetUserChoice();
        }

        _userChoice = null;
    }

    private bool UpdateDrawings(TimeSpan now, bool isPlaying)
    {
        if (!isPlaying || _file.FindNextTime() is not { } nextTime)
        {
            _lastUpdate = null;
            return false;
        }

        var passedTime = now - (_lastUpdate ?? now);
        if (_wasHidden && passedTime > MaximumDelay)
        {
            passedTime = MaximumDelay;
        }

        Time += passedTime.TotalSeconds;
        _lastUpdate = now;
        _wasHidden = !_file.CheckVisibility();
        if (_wasHidden)
        {
            return false;
        }

        if (nextTime > Time)
        {
            Wait(now + TimeSpan.FromSeconds(nextTime - Time));
            return false;
        }

        // If a drawing needs a lot of time, at least half of the time remains for the rest of the
        // application.
        var start = Stopwatch.GetTimestamp();
        _file.DrawCurrentMoment();
        var pause = Stopwatch.GetElapsedTime(start) * 2;
        if (pause < FrameTime)
        {
            pause = FrameTime;
        }

        Wait(now + pause);
        return true;
    }

    // Of several moments, the first one counts.
    private void Wait(TimeSpan? time)
    {
        if (NextUpdate is null || time < NextUpdate)
        {
            NextUpdate = time ?? NextUpdate;
        }
    }
}
