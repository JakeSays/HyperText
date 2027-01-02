using System;
using HyperText.Layout.Boxes;
using HyperText.Painting.Images;
using HyperText.Painting.Pages;
using HyperText.Ui.Common.Hosting;

namespace HyperText.Ui.Common.Html;

// Animated images, and the animations of style sheets
public abstract partial class HtmlController
{
    // A layout that needs more than about half of the time between two pictures of a usual screen
    // is slow.
    private static readonly TimeSpan MaximumFrameTime = TimeSpan.FromMilliseconds(8);

    private readonly AnimationPlayer _animations;

    // The image that the user pressed. Moving away before the release cancels the click.
    private ImageAnimation? _pressedAnimation;

    // Whether the user holds the Shift key, so that the click only belongs to the image.
    private bool _isAnimationClick;

    // Waits for the next change of an animation in a style sheet. The timer does not run while each
    // frame of the screen is a new one.
    private readonly ControllerTimer _frameTimer;
    private bool _isFrameRequested;

    // Whether the control was hidden when it was drawn the last time.
    private bool _isDrawnHidden;

    internal bool PlayAnimations
    {
        get;
        set
        {
            if (field != value)
            {
                ChangeLook(ref field, value);
                _animations.ChangeSettings(value, AnimationLoopCount);
            }
        }
    } = true;

    internal int? AnimationLoopCount
    {
        get;
        set
        {
            if (field != value)
            {
                ChangeLook(ref field, value);
                _animations.ChangeSettings(PlayAnimations, value);
            }
        }
    }

    // Runs after each drawing of the message. Some toolkits also draw controls that are hidden, but
    // their animations have to wait.
    private void StartAnimations(LoadedDocument loadedDocument)
    {
        _isDrawnHidden = !Host.IsVisible;
        if (_isDrawnHidden)
        {
            return;
        }

        loadedDocument.StartClock();
        ScheduleFrame(loadedDocument);
    }

    // Prepares the next picture of the message if a style sheet animates something.
    private void ScheduleFrame(LoadedDocument loadedDocument)
    {
        _frameTimer.Stop();
        if (_isFrameRequested || loadedDocument.FindRemainingTime() is not { } wait)
        {
            return;
        }

        // If the layout is slow, at least half of the time remains for the rest of the application.
        var pause = loadedDocument.RenderTime > MaximumFrameTime && loadedDocument.RenderTime > wait
            ? loadedDocument.RenderTime
            : wait;
        if (pause > TimeSpan.Zero)
        {
            _frameTimer.Interval = pause;
            _frameTimer.Start();
        }
        else if (Host.IsInWindow)
        {
            _isFrameRequested = true;
            Host.RequestFrame(DrawFrame);
        }
    }

    private void DrawFrame()
    {
        _frameTimer.Stop();
        _isFrameRequested = false;
        if (_loadedDocument?.FindRemainingTime() == TimeSpan.Zero)
        {
            _isFollowingScroller |= _loadedDocument.DependsOnVisibleArea;
            UpdatePage();
        }
        else if (_loadedDocument is not null)
        {
            ScheduleFrame(_loadedDocument);
        }
    }

    // An image in the background of an element does not count, because clicks belong to the
    // element.
    private static ImageAnimation? FindAnimation(PageHit hit)
    {
        return ((hit.Node as LayoutReplaced)?.Content?.Image as ImageFile)?.Animation;
    }
}
