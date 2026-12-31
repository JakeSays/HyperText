using System.Collections.Generic;
using HyperText.Painting.Display;

namespace HyperText.Painting.Recoloring;

// The color or the image behind some content. The new color of this content depends on it.
internal sealed class Backdrop
{
    // Below this contrast, people hardly see a difference. Some messages hide text this way, and it
    // must not appear.
    private const float SubtleContrast = 1.5f;

    // The minimum for normal text in the standard WCAG
    private const float ReadableContrast = 4.5f;

    private readonly DarkColors _colors;
    private readonly Dictionary<PaintColor, PaintColor> _textColors = [];
    private readonly Dictionary<PaintColor, PaintColor> _shapeColors = [];

    // The color in the message, and the one on the screen. An image does not have a single color.
    public PaintColor Original { get; }

    public PaintColor Current { get; }

    public bool IsImage { get; }

    // Whether content in front of this keeps its color, because the backdrop does.
    public bool IsUnchanged => IsImage || Original == Current;

    public Backdrop(DarkColors colors, PaintColor original, PaintColor current)
    {
        _colors = colors;
        Original = original;
        Current = current;
    }

    // An image
    public Backdrop(DarkColors colors)
    {
        _colors = colors;
        IsImage = true;
    }

    // The same with a transparent color on top
    public Backdrop Cover(PaintColor original, PaintColor current)
    {
        return IsImage
            ? this
            : new Backdrop(_colors, DarkColors.Mix(original, Original), DarkColors.Mix(current, Current));
    }

    // Text stays as readable as it was.
    public PaintColor FindTextColor(PaintColor color)
    {
        if (IsUnchanged)
        {
            return color;
        }

        if (!_textColors.TryGetValue(color, out var result))
        {
            var contrast = DarkColors.FindContrast(DarkColors.Mix(color, Original), Original);
            result = DarkColors.EnsureContrast(FindShapeColor(color), Current, float.Min(contrast, ReadableContrast));
            _textColors.Add(color, result);
        }

        return result;
    }

    // The color of a line or of another shape in front of this
    public PaintColor FindShapeColor(PaintColor color)
    {
        if (IsUnchanged)
        {
            return color;
        }

        if (!_shapeColors.TryGetValue(color, out var result))
        {
            result = Convert(color);
            _shapeColors.Add(color, result);
        }

        return result;
    }

    // A shadow stays dark. Only a light one that the user did not see before has to follow the
    // background.
    public PaintColor FindShadowColor(PaintColor color)
    {
        return IsUnchanged || !IsSubtle(color)
            ? color
            : _colors.DarkenBackground(color);
    }

    private PaintColor Convert(PaintColor color)
    {
        if (IsSubtle(color))
        {
            return _colors.DarkenBackground(color);
        }

        // White text on a colored button stays white, because the button only becomes darker.
        return color.GetLuminance() > Original.GetLuminance()
            ? color
            : _colors.Invert(color);
    }

    private bool IsSubtle(PaintColor color)
    {
        return DarkColors.FindContrast(color, Original) < SubtleContrast;
    }
}
