using Avalonia;
using Std.Html.Layout.Boxes;
using Std.Html.Painting.Images;
using Std.Html.Painting.Pages;

namespace Std.Html.Controls.Messages;

// Animated images
public abstract partial class MessageControl
{
    /// <summary>Defines the property <see cref="PlayAnimations" />.</summary>
    public static readonly StyledProperty<bool> PlayAnimationsProperty =
        AvaloniaProperty.Register<MessageControl, bool>(nameof(PlayAnimations), true);

    /// <summary>Defines the property <see cref="AnimationLoopCount" />.</summary>
    public static readonly StyledProperty<int?> AnimationLoopCountProperty =
        AvaloniaProperty.Register<MessageControl, int?>(nameof(AnimationLoopCount), validate: static count => count is null or > 0);

    private readonly AnimationPlayer _animations;

    // The image that the user pressed. Moving away before the release cancels the click.
    private ImageAnimation? _pressedAnimation;

    // Whether the user holds the Shift key, so that the click only belongs to the image.
    private bool _isAnimationClick;

    /// <summary>
    /// Whether animated images play. Otherwise, they show their first frame. In both cases, a click on such an image stops or plays it. If the
    /// image is a link, the user has to hold the Shift key. The default is true.
    /// </summary>
    public bool PlayAnimations
    {
        get => GetValue(PlayAnimationsProperty);
        set => SetValue(PlayAnimationsProperty, value);
    }

    /// <summary>
    /// How often an animated image plays before it stops at its last frame. If the value is null, the file of the image decides, and most of
    /// them never stop. This is the default.
    /// </summary>
    public int? AnimationLoopCount
    {
        get => GetValue(AnimationLoopCountProperty);
        set => SetValue(AnimationLoopCountProperty, value);
    }

    // An image in the background of an element does not count, because clicks belong to the element.
    private static ImageAnimation? FindAnimation(PageHit hit)
    {
        return ((hit.Node as LayoutReplaced)?.Content?.Image as BitmapFile)?.Animation;
    }
}
