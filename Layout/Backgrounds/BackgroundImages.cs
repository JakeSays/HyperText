using HyperText.Css.Values;
using HyperText.Style;

namespace HyperText.Layout.Backgrounds;

// Finds out whether the background of a style is visible.
internal static class BackgroundImages
{
    // The number of images in the value of a property such as "background-image" or "mask-image"
    public static int Count(CssValue images)
    {
        if (images is not CssListValue list)
        {
            return images is CssKeywordValue
                ? 0
                : 1;
        }

        var count = 0;
        foreach (var image in list.Values)
        {
            count += Count(image);
        }

        return count;
    }

    // Whether the background has a color or at least one image.
    public static bool HasBackground(ComputedStyle style)
    {
        return Count(style.Background.BackgroundImage) > 0 || style.Resolve(style.Background.BackgroundColor).Alpha > 0;
    }
}
