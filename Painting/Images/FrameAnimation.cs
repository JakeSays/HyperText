using System;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Painting.Display;
using SkiaSharp;

namespace HyperText.Painting.Images;

// Plays an image whose file contains several frames.
internal sealed class FrameAnimation : ImageAnimation
{
    // How long to wait if the next frame is not ready in time
    private static readonly TimeSpan RetryTime = TimeSpan.FromMilliseconds(5);

    private readonly FrameDecoder _decoder;
    private readonly SKImage _firstFrame;

    // Protects the next three fields, because both threads use them.
    private readonly Lock _lock = new();
    private SKImage _currentFrame;

    // Whether the current frame was drawn at least once. Otherwise, the image is not in the visible
    // part of the window.
    private bool _wasDrawn;

    // Whether the animation continues after the next drawing of the image.
    private bool _isWaiting = true;

    private int _index;
    private int _completedLoops;

    // When the next frame follows, or null while the animation does not run
    private TimeSpan? _frameEnd;
    private Task<SKImage?>? _nextFrame;
    private bool _isDamaged;

    // Whether the user has started or stopped this image, or null if the settings decide.
    private bool? _userChoice;

    public FrameAnimation(FrameDecoder decoder, SKImage firstFrame)
    {
        _decoder = decoder;
        _firstFrame = firstFrame;
        _currentFrame = firstFrame;
    }

    // The frame for drawing. The caller has to dispose it soon, because the animation waits for
    // this.
    public ImageFrame GetCurrentFrame()
    {
        _lock.Enter();
        _wasDrawn = true;
        if (_isWaiting)
        {
            _isWaiting = false;
            NotifyAppeared();
        }

        return new ImageFrame(_currentFrame, _lock);
    }

    public override bool Update(TimeSpan now, bool playsAutomatically, int? loopCount)
    {
        NextUpdate = null;
        if (!IsPlaying(playsAutomatically, loopCount))
        {
            // An image that the user has stopped keeps its frame.
            _frameEnd = null;
            return _userChoice is null && !playsAutomatically && Restart();
        }

        if (_frameEnd is null && !CheckVisibility())
        {
            return false;
        }

        var end = _frameEnd ?? now + _decoder.Durations[_index];
        var nextIndex = (_index + 1) % _decoder.Durations.Length;
        _frameEnd = end;
        _nextFrame ??= Task.Run(() => _decoder.Decode(nextIndex));
        if (now < end)
        {
            NextUpdate = end;
            return false;
        }

        if (!CheckVisibility())
        {
            _frameEnd = null;
            return false;
        }

        if (!_nextFrame.IsCompleted)
        {
            NextUpdate = now + RetryTime;
            return false;
        }

        if (!_nextFrame.IsCompletedSuccessfully || _nextFrame.Result is not { } frame)
        {
            _isDamaged = true;
            return false;
        }

        _nextFrame = null;
        _index = nextIndex;
        _completedLoops += nextIndex == 0
            ? 1
            : 0;
        ShowFrame(frame);

        // A slow computer plays the image slower, but does not leave out frames.
        var nextEnd = end + _decoder.Durations[nextIndex];
        _frameEnd = nextEnd < now
            ? now
            : nextEnd;
        NextUpdate = _frameEnd;
        return true;
    }

    public override bool Choose(bool isPlaying, int? loopCount)
    {
        _userChoice = isPlaying;
        return isPlaying && IsFinished(loopCount) && Restart();
    }

    public override void ForgetUserChoice()
    {
        _userChoice = null;
    }

    public override bool IsPlaying(bool playsAutomatically, int? loopCount)
    {
        return !_isDamaged && (_userChoice ?? playsAutomatically) && !IsFinished(loopCount);
    }

    // At the end, the last frame stays visible.
    private bool IsFinished(int? loopCount)
    {
        return (loopCount ?? _decoder.LoopCount) is { } maximum
            && _index == _decoder.Durations.Length - 1
            && _completedLoops + 1 >= maximum;
    }

    private bool Restart()
    {
        _frameEnd = null;
        _completedLoops = 0;
        if (_index == 0)
        {
            return false;
        }

        if (_nextFrame is not null)
        {
            _ = Discard(_nextFrame);
            _nextFrame = null;
        }

        _index = 0;
        ShowFrame(_firstFrame);
        return true;
    }

    private void ShowFrame(SKImage frame)
    {
        SKImage previousFrame;
        lock (_lock)
        {
            previousFrame = _currentFrame;
            _currentFrame = frame;
            _wasDrawn = false;
        }

        // Each frame can need several megabytes, so they do not wait for the garbage collector.
        if (previousFrame != _firstFrame)
        {
            previousFrame.Dispose();
        }
    }

    // Whether the current frame is visible. If it is not, the event follows as soon as this
    // changes.
    private bool CheckVisibility()
    {
        lock (_lock)
        {
            _isWaiting = !_wasDrawn;
            return _wasDrawn;
        }
    }

    private static async Task Discard(Task<SKImage?> decoding)
    {
        var frame = await decoding.ConfigureAwait(false);
        frame?.Dispose();
    }
}
