using System;
using System.Diagnostics;
using Avalonia.Threading;
using HyperText.Painting.Images;

namespace HyperText.Controls.Html;

// Moves the animated images of a message at the right time, also SVG files. The timer only runs
// while such an image is visible.
internal sealed class AnimationPlayer
{
    private readonly Action _redraw;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly DispatcherTimer _timer = new();
    private ImageStore? _images;
    private bool _playsAutomatically = true;

    // How often an image plays, or null if the number in its file applies
    private int? _loopCount;

    // Another number means that at least one image looks different.
    public int Version { get; private set; }

    // The method has to draw the message again. The layout stays the same.
    public AnimationPlayer(Action redraw)
    {
        _redraw = redraw;
        _timer.Tick += (_, _) => Update();
    }

    // Plays the images of another message. The store is null while the control is empty.
    public void ChangeImages(ImageStore? images)
    {
        _timer.Stop();
        if (_images is not null)
        {
            _images.AnimationAppeared -= OnAppeared;
        }

        _images = images;
        if (_images is not null)
        {
            _images.AnimationAppeared += OnAppeared;
        }
    }

    public void ChangeSettings(bool playsAutomatically, int? loopCount)
    {
        if (playsAutomatically != _playsAutomatically)
        {
            foreach (var animation in _images?.GetAnimations() ?? [])
            {
                animation.ForgetUserChoice();
            }
        }

        _playsAutomatically = playsAutomatically;
        _loopCount = loopCount;
        Update();
    }

    // Stops an image, or plays it again.
    public void Toggle(ImageAnimation animation)
    {
        if (animation.Toggle(_playsAutomatically, _loopCount))
        {
            Redraw();
        }

        Update();
    }

    private void Update()
    {
        _timer.Stop();
        if (_images is null)
        {
            return;
        }

        var hasChanged = false;
        TimeSpan? nextUpdate = null;
        foreach (var animation in _images.GetAnimations())
        {
            hasChanged |= animation.Update(_clock.Elapsed, _playsAutomatically, _loopCount);
            if (animation.NextUpdate is { } time && (nextUpdate is not { } earliestTime || time < earliestTime))
            {
                nextUpdate = time;
            }
        }

        if (hasChanged)
        {
            Redraw();
        }

        if (nextUpdate is { } next)
        {
            var delay = next - _clock.Elapsed;
            _timer.Interval = delay > TimeSpan.Zero
                ? delay
                : TimeSpan.Zero;
            _timer.Start();
        }
    }

    private void Redraw()
    {
        Version++;
        _redraw();
    }

    // The thread that draws must not wait for anything.
    private void OnAppeared()
    {
        Dispatcher.UIThread.Post(Update);
    }
}
