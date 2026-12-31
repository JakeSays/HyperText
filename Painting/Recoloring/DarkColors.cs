using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Css.Colors;
using HyperText.Painting.Display;

namespace HyperText.Painting.Recoloring;

// Calculates the dark version of colors. Only the lightness changes, so a red warning stays red.
// The calculations use the color space Oklab, in which the same distance between two colors looks
// the same everywhere.
internal sealed class DarkColors
{
    // Darker backgrounds stay as they are.
    private const float MiddleLightness = 0.5f;

    private readonly Dictionary<PaintColor, PaintColor> _backgrounds = [];
    private readonly Vector3 _background;
    private readonly Vector3 _text;

    public DarkColors(DarkPalette palette)
    {
        _background = ToLab(palette.Background);
        _text = ToLab(palette.Text);
    }

    // The contrast between two opaque colors, from 1 to 21, as in the standard WCAG
    public static float FindContrast(PaintColor first, PaintColor second)
    {
        const float Glare = 0.05f;
        var firstLuminance = first.GetLuminance() + Glare;
        var secondLuminance = second.GetLuminance() + Glare;
        return firstLuminance > secondLuminance
            ? firstLuminance / secondLuminance
            : secondLuminance / firstLuminance;
    }

    // The color that the user sees when a transparent one covers another one
    public static PaintColor Mix(PaintColor top, PaintColor bottom)
    {
        return new PaintColor(Vector3.Lerp(bottom.Channels, top.Channels, float.Clamp(top.Alpha, 0, 1)), 1);
    }

    // White becomes the background of the palette, and all other light colors become a bit lighter
    // than that.
    public PaintColor DarkenBackground(PaintColor color)
    {
        if (!_backgrounds.TryGetValue(color, out var result))
        {
            result = Darken(color);
            _backgrounds.Add(color, result);
        }

        return result;
    }

    private PaintColor Darken(PaintColor color)
    {
        // A bright color such as the yellow of a text marker has to stand out from the page.
        const float ColorfulnessFactor = 0.6f;
        var lab = ToLab(color);
        var strength = (lab.X - MiddleLightness) / (1 - MiddleLightness);
        if (strength <= 0)
        {
            return color;
        }

        var tint = GetTint(lab);
        var lightness = float.Lerp(MiddleLightness, _background.X, strength) + (tint.Length() * ColorfulnessFactor);
        return FromLab(new Vector3(float.Min(lightness, MiddleLightness), 0, 0) + tint + (GetTint(_background) * strength), color.Alpha);
    }

    // Black becomes the text color of the palette, and white its background.
    public PaintColor Invert(PaintColor color)
    {
        var lab = ToLab(color);
        var lightness = float.Lerp(_text.X, _background.X, lab.X);
        var tint = Vector3.Lerp(GetTint(_text), GetTint(_background), lab.X);
        return FromLab(new Vector3(lightness, lab.Y, lab.Z) + tint, color.Alpha);
    }

    // Changes the lightness until the contrast with a background is large enough, or as large as
    // possible.
    public static PaintColor EnsureContrast(PaintColor color, PaintColor background, float contrast)
    {
        const int StepCount = 8;
        const float MiddleLuminance = 0.18f;
        if (FindContrast(Mix(color, background), background) >= contrast)
        {
            return color;
        }

        var lab = ToLab(color);
        var start = lab.X;
        var end = background.GetLuminance() < MiddleLuminance
            ? 1f
            : 0f;
        for (var i = 0; i < StepCount; i++)
        {
            var middle = (start + end) / 2;
            var candidate = FromLab(new Vector3(middle, lab.Y, lab.Z), color.Alpha);
            if (FindContrast(Mix(candidate, background), background) >= contrast)
            {
                end = middle;
            }
            else
            {
                start = middle;
            }
        }

        return FromLab(new Vector3(end, lab.Y, lab.Z), color.Alpha);
    }

    // The part of a color that makes it different from gray
    private static Vector3 GetTint(Vector3 lab)
    {
        return new Vector3(0, lab.Y, lab.Z);
    }

    private static Vector3 ToLab(PaintColor color)
    {
        return CssColorConversion.Convert(CssColorSpace.Srgb, CssColorSpace.Oklab, color.Channels);
    }

    // Many bright colors do not exist in a dark version, so these become more gray.
    private static PaintColor FromLab(Vector3 lab, float alpha)
    {
        const int StepCount = 8;
        const float MaximumByte = 255;
        var channels = ToSrgb(lab);
        if (!IsVisible(channels))
        {
            var valid = 0f;
            var invalid = 1f;
            for (var i = 0; i < StepCount; i++)
            {
                var middle = (valid + invalid) / 2;
                if (IsVisible(ToSrgb(new Vector3(lab.X, lab.Y * middle, lab.Z * middle))))
                {
                    valid = middle;
                }
                else
                {
                    invalid = middle;
                }
            }

            channels = ToSrgb(new Vector3(lab.X, lab.Y * valid, lab.Z * valid));
        }

        var bytes = Vector3.Round(Vector3.Clamp(channels, Vector3.Zero, Vector3.One) * MaximumByte);
        return new PaintColor(bytes / MaximumByte, alpha);
    }

    private static Vector3 ToSrgb(Vector3 lab)
    {
        return CssColorConversion.Convert(CssColorSpace.Oklab, CssColorSpace.Srgb, lab);
    }

    private static bool IsVisible(Vector3 channels)
    {
        const float Tolerance = 0.002f;
        var minimum = MathF.Min(channels.X, MathF.Min(channels.Y, channels.Z));
        var maximum = MathF.Max(channels.X, MathF.Max(channels.Y, channels.Z));
        return minimum >= -Tolerance && maximum <= 1 + Tolerance;
    }
}
