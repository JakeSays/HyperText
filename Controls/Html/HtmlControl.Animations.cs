using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using HyperText.Layout.Boxes;
using HyperText.Painting.Images;
using HyperText.Painting.Pages;

namespace HyperText.Controls.Html;

// Animated images, and the animations of style sheets
public abstract partial class HtmlControl
{
    // A layout that needs more than about half of the time between two pictures of a usual screen
    // is slow.
    private static readonly TimeSpan MaximumFrameTime = TimeSpan.FromMilliseconds(8);

    /// <summary>Defines the property <see cref="PlayAnimations" />.</summary>
    public static readonly StyledProperty<bool> PlayAnimationsProperty =
        AvaloniaProperty.Register<HtmlControl, bool>(nameof(PlayAnimations), true);

    /// <summary>Defines the property <see cref="AnimationLoopCount" />.</summary>
    public static readonly StyledProperty<int?> AnimationLoopCountProperty =
        AvaloniaProperty.Register<HtmlControl, int?>(nameof(AnimationLoopCount), validate: static count => count is null or > 0);

    private readonly AnimationPlayer _animations;

    // The image that the user pressed. Moving away before the release cancels the click.
    private ImageAnimation? _pressedAnimation;

    // Whether the user holds the Shift key, so that the click only belongs to the image.
    private bool _isAnimationClick;

    // Waits for the next change of an animation in a style sheet. The timer does not run while each
    // frame of the screen is a new one.
    private readonly DispatcherTimer _frameTimer = new();
    private bool _isFrameRequested;

    // Whether the control was hidden when it was drawn the last time.
    private bool _isDrawnHidden;

    /// <summary>
    /// Whether animations play. Otherwise, animated images show their first frame, and everything
    /// that a style sheet animates looks as if this was finished already. In both cases, a click on
    /// an animated image stops or plays it. If the image is a link, the user has to hold the Shift
    /// key. The default is true.
    /// </summary>
    public bool PlayAnimations
    {
        get => GetValue(PlayAnimationsProperty);
        set => SetValue(PlayAnimationsProperty, value);
    }

    /// <summary>
    /// How often an animated image plays before it stops at its last frame. If the value is null,
    /// the file of the image decides, and most of them never stop. This is the default. An
    /// animation of a style sheet repeats at most this often.
    /// </summary>
    public int? AnimationLoopCount
    {
        get => GetValue(AnimationLoopCountProperty);
        set => SetValue(AnimationLoopCountProperty, value);
    }

    // Runs after each drawing of the message. Avalonia also draws controls that are hidden, but
    // their animations have to wait.
    private void StartAnimations(LoadedDocument loadedDocument)
    {
        _isDrawnHidden = !IsEffectivelyVisible;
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
        else if (TopLevel.GetTopLevel(this) is { } window)
        {
            _isFrameRequested = true;
            window.RequestAnimationFrame(_ => DrawFrame());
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
