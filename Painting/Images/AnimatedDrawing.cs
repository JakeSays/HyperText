using System;
using System.Threading;
using HyperText.Painting.Display;

namespace HyperText.Painting.Images;

// The drawing of an SVG file for one size. The thread of the user interface replaces the steps
// while the file moves, and the one that draws the page uses them.
internal sealed class AnimatedDrawing
{
    private readonly Action _notifyAppeared;

    // Protects the other fields, because both threads use them.
    private readonly Lock _lock = new();

    // Whether the current steps were drawn at least once. Otherwise, the image is not in the
    // visible part of the window.
    private bool _wasDrawn;

    // Whether the animation continues after the next drawing of the image.
    private bool _isWaiting = true;

    public DisplayList Steps { get; private set; }

    // Whether the steps do not show the current moment. An image that nobody sees stays like this.
    public bool IsOutdated { get; set; }

    // The method runs on the thread that draws when the image is visible again.
    public AnimatedDrawing(DisplayList steps, Action notifyAppeared)
    {
        Steps = steps;
        _notifyAppeared = notifyAppeared;
    }

    public DisplayList GetCurrentSteps()
    {
        DisplayList steps;
        bool hasAppeared;
        lock (_lock)
        {
            steps = Steps;
            hasAppeared = _isWaiting;
            _isWaiting = false;
            _wasDrawn = true;
        }

        if (hasAppeared)
        {
            _notifyAppeared();
        }

        return steps;
    }

    // The last argument is false if the caller continues with the next picture after a certain
    // time.
    public void ChangeSteps(DisplayList steps, bool isWaiting)
    {
        lock (_lock)
        {
            Steps = steps;
            _wasDrawn = false;
            _isWaiting = isWaiting;
        }

        IsOutdated = false;
    }

    // Whether the current steps are visible. If they are not, the method follows as soon as this
    // changes.
    public bool CheckVisibility()
    {
        lock (_lock)
        {
            _isWaiting = !_wasDrawn;
            return _wasDrawn;
        }
    }
}
