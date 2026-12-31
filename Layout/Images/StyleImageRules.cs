using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Layout.Boxes;
using HyperText.Style;
using HyperText.Style.Images;

namespace HyperText.Layout.Images;

// The rules for images in styles, as far as they do not depend on the drawing.
internal static class StyleImageRules
{
    // The first image of an "image-set" with enough pixels for the screen, or else the one with the
    // most pixels. The result is null if all formats are unknown.
    public static CssImageChoice? FindBestChoice(CssImageSetValue set, ComputedStyle style, ImageFormats formats)
    {
        CssImageChoice? best = null;
        foreach (var choice in set.Choices)
        {
            var resolution = FindResolution(choice);
            if (resolution <= 0 || !formats.Supports(choice.MimeType))
            {
                continue;
            }

            if (best is null || IsBetter(resolution, FindResolution(best)))
            {
                best = choice;
            }
        }

        return best;

        bool IsBetter(float resolution, float bestResolution)
        {
            return bestResolution < style.EffectiveZoom
                ? resolution > bestResolution
                : resolution >= style.EffectiveZoom && resolution < bestResolution;
        }
    }

    // How many pixels the image has for each CSS pixel
    public static float FindResolution(CssImageChoice choice)
    {
        return choice.Resolution switch
        {
            CssNumericValue number => (float)(number.Number * CssUnits.GetCanonicalFactor(number.Unit)),
            CssMathValue calculation => (float)(calculation.FindKnownNumber() ?? 1),
            _ => 1,
        };
    }

    // How much the second image of a "cross-fade" counts, from 0 to 1
    public static float FindAmount(CssCrossFadeValue mixture)
    {
        const float Middle = 0.5f;
        const double FullPercentage = 100;
        var amount = mixture.Amount switch
        {
            CssNumericValue { Unit: CssUnit.Percentage } percentage => percentage.Number / FullPercentage,
            CssNumericValue number => number.Number,
            CssMathValue calculation => calculation.FindKnownNumber(),
            _ => null,
        };
        return float.Clamp((float?)amount ?? Middle, 0, 1);
    }

    // The size of such a mixture is between those of both images. A single color does not have any
    // influence on it.
    public static ReplacedContent FindMixedSize(
        ReplacedContent first,
        bool isFirstColor,
        ReplacedContent second,
        bool isSecondColor,
        float amount,
        ContentImage image)
    {
        if (isFirstColor || isSecondColor)
        {
            var other = isFirstColor
                ? second
                : first;
            return other.Scale(1, image);
        }

        return first.HasSameSize(second)
            ? first.Scale(1, image)
            : ReplacedContent.Mix(first, second, amount, image);
    }
}
