using System;
using System.Collections.Immutable;

namespace HyperText.Css.Conditions;

// The features that Chromium 159 supports. An unknown feature makes a condition neither true nor
// false.
internal static class CssMediaFeatures
{
    private const CssFeatureScopes MediaAndSize = CssFeatureScopes.Media | CssFeatureScopes.Size;

    private static readonly ImmutableArray<CssMediaFeatureDefinition> Definitions =
    [
        new(CssMediaFeature.Width, "width", MediaAndSize, CssMediaFeatureKind.Length, "min-width", "max-width"),
        new(CssMediaFeature.Height, "height", MediaAndSize, CssMediaFeatureKind.Length, "min-height", "max-height"),
        new(CssMediaFeature.InlineSize, "inline-size", CssFeatureScopes.Size, CssMediaFeatureKind.Length, "min-inline-size", "max-inline-size"),
        new(CssMediaFeature.BlockSize, "block-size", CssFeatureScopes.Size, CssMediaFeatureKind.Length, "min-block-size", "max-block-size"),
        new(CssMediaFeature.AspectRatio, "aspect-ratio", MediaAndSize, CssMediaFeatureKind.Ratio, "min-aspect-ratio", "max-aspect-ratio"),
        new(CssMediaFeature.Orientation, "orientation", MediaAndSize, CssValueKeyword.Portrait, CssValueKeyword.Landscape),
        new(CssMediaFeature.PrefersColorScheme, "prefers-color-scheme", CssFeatureScopes.Media, CssValueKeyword.Dark, CssValueKeyword.Light),
        new(
            CssMediaFeature.DeviceWidth,
            "device-width",
            CssFeatureScopes.Media,
            CssMediaFeatureKind.Length,
            "min-device-width",
            "max-device-width"),
        new(
            CssMediaFeature.DeviceHeight,
            "device-height",
            CssFeatureScopes.Media,
            CssMediaFeatureKind.Length,
            "min-device-height",
            "max-device-height"),
        new(
            CssMediaFeature.DeviceAspectRatio,
            "device-aspect-ratio",
            CssFeatureScopes.Media,
            CssMediaFeatureKind.Ratio,
            "min-device-aspect-ratio",
            "max-device-aspect-ratio"),
        new(
            CssMediaFeature.DevicePixelRatio,
            "-webkit-device-pixel-ratio",
            CssFeatureScopes.Media,
            CssMediaFeatureKind.Number,
            "-webkit-min-device-pixel-ratio",
            "-webkit-max-device-pixel-ratio"),
        new(CssMediaFeature.Resolution, "resolution", CssFeatureScopes.Media, CssMediaFeatureKind.Resolution, "min-resolution", "max-resolution"),
        new(CssMediaFeature.Color, "color", CssFeatureScopes.Media, CssMediaFeatureKind.Integer, "min-color", "max-color"),
        new(CssMediaFeature.ColorIndex, "color-index", CssFeatureScopes.Media, CssMediaFeatureKind.Integer, "min-color-index", "max-color-index"),
        new(CssMediaFeature.Monochrome, "monochrome", CssFeatureScopes.Media, CssMediaFeatureKind.Integer, "min-monochrome", "max-monochrome"),
        new(CssMediaFeature.HorizontalViewportSegments, "horizontal-viewport-segments", CssFeatureScopes.Media, CssMediaFeatureKind.Integer),
        new(CssMediaFeature.VerticalViewportSegments, "vertical-viewport-segments", CssFeatureScopes.Media, CssMediaFeatureKind.Integer),
        new(CssMediaFeature.Grid, "grid", CssFeatureScopes.Media, CssMediaFeatureKind.Flag),
        new(CssMediaFeature.Transform3d, "-webkit-transform-3d", CssFeatureScopes.Media, CssMediaFeatureKind.Number),
        new(CssMediaFeature.Hover, "hover", CssFeatureScopes.Media, CssValueKeyword.None, CssValueKeyword.Hover),
        new(CssMediaFeature.AnyHover, "any-hover", CssFeatureScopes.Media, CssValueKeyword.None, CssValueKeyword.Hover),
        new(CssMediaFeature.Pointer, "pointer", CssFeatureScopes.Media, CssValueKeyword.None, CssValueKeyword.Coarse, CssValueKeyword.Fine),
        new(CssMediaFeature.AnyPointer, "any-pointer", CssFeatureScopes.Media, CssValueKeyword.None, CssValueKeyword.Coarse, CssValueKeyword.Fine),
        new(CssMediaFeature.ColorGamut, "color-gamut", CssFeatureScopes.Media, CssValueKeyword.Srgb, CssValueKeyword.P3, CssValueKeyword.Rec2020),
        new(CssMediaFeature.DynamicRange, "dynamic-range", CssFeatureScopes.Media, CssValueKeyword.Standard, CssValueKeyword.High),
        new(CssMediaFeature.Scan, "scan", CssFeatureScopes.Media, CssValueKeyword.Interlace, CssValueKeyword.Progressive),
        new(CssMediaFeature.Scripting, "scripting", CssFeatureScopes.Media, CssValueKeyword.Enabled, CssValueKeyword.InitialOnly, CssValueKeyword.None),
        new(CssMediaFeature.Update, "update", CssFeatureScopes.Media, CssValueKeyword.None, CssValueKeyword.Fast, CssValueKeyword.Slow),
        new(CssMediaFeature.OverflowInline, "overflow-inline", CssFeatureScopes.Media, CssValueKeyword.None, CssValueKeyword.Scroll),
        new(
            CssMediaFeature.OverflowBlock,
            "overflow-block",
            CssFeatureScopes.Media,
            CssValueKeyword.None,
            CssValueKeyword.Scroll,
            CssValueKeyword.Paged),
        new(CssMediaFeature.ForcedColors, "forced-colors", CssFeatureScopes.Media, CssValueKeyword.None, CssValueKeyword.Active),
        new(CssMediaFeature.DevicePosture, "device-posture", CssFeatureScopes.Media, CssValueKeyword.Continuous, CssValueKeyword.Folded),
        new(
            CssMediaFeature.PrefersContrast,
            "prefers-contrast",
            CssFeatureScopes.Media,
            CssValueKeyword.NoPreference,
            CssValueKeyword.More,
            CssValueKeyword.Less,
            CssValueKeyword.Custom),
        new(
            CssMediaFeature.PrefersReducedMotion,
            "prefers-reduced-motion",
            CssFeatureScopes.Media,
            CssValueKeyword.NoPreference,
            CssValueKeyword.Reduce),
        new(
            CssMediaFeature.PrefersReducedTransparency,
            "prefers-reduced-transparency",
            CssFeatureScopes.Media,
            CssValueKeyword.NoPreference,
            CssValueKeyword.Reduce),
        new(
            CssMediaFeature.DisplayMode,
            "display-mode",
            CssFeatureScopes.Media,
            CssValueKeyword.Fullscreen,
            CssValueKeyword.Unframed,
            CssValueKeyword.Standalone,
            CssValueKeyword.MinimalUi,
            CssValueKeyword.WindowControlsOverlay,
            CssValueKeyword.Browser,
            CssValueKeyword.Tabbed,
            CssValueKeyword.PictureInPicture),
        new(
            CssMediaFeature.Stuck,
            "stuck",
            CssFeatureScopes.ScrollState,
            CssValueKeyword.None,
            CssValueKeyword.Top,
            CssValueKeyword.Left,
            CssValueKeyword.Bottom,
            CssValueKeyword.Right,
            CssValueKeyword.BlockStart,
            CssValueKeyword.BlockEnd,
            CssValueKeyword.InlineStart,
            CssValueKeyword.InlineEnd),
        new(
            CssMediaFeature.Snapped,
            "snapped",
            CssFeatureScopes.ScrollState,
            CssValueKeyword.None,
            CssValueKeyword.Block,
            CssValueKeyword.Inline,
            CssValueKeyword.X,
            CssValueKeyword.Y,
            CssValueKeyword.Both),
        new(CssMediaFeature.Scrollable, "scrollable", CssFeatureScopes.ScrollState, ScrollDirections),
        new(CssMediaFeature.Scrolled, "scrolled", CssFeatureScopes.ScrollState, ScrollDirections),

        // Chromium also supports this one in "@media", where it does not have a meaning.
        new(CssMediaFeature.Fallback, "fallback", CssFeatureScopes.Media | CssFeatureScopes.Anchored, CssMediaFeatureKind.Fallback),
    ];

    private static ImmutableArray<CssValueKeyword> ScrollDirections =>
    [
        CssValueKeyword.None,
        CssValueKeyword.Top,
        CssValueKeyword.Left,
        CssValueKeyword.Bottom,
        CssValueKeyword.Right,
        CssValueKeyword.BlockStart,
        CssValueKeyword.BlockEnd,
        CssValueKeyword.InlineStart,
        CssValueKeyword.InlineEnd,
        CssValueKeyword.Block,
        CssValueKeyword.Inline,
        CssValueKeyword.X,
        CssValueKeyword.Y,
    ];

    // The case of the name does not matter. The result is null for an unknown feature, and for one
    // that is not possible here.
    public static CssMediaFeatureDefinition? Find(ReadOnlySpan<char> name, CssFeatureScopes scope, out CssFeaturePrefix prefix)
    {
        prefix = CssFeaturePrefix.None;
        foreach (var definition in Definitions)
        {
            if ((definition.Scopes & scope) == 0)
            {
                continue;
            }

            if (name.Equals(definition.Name, StringComparison.OrdinalIgnoreCase))
            {
                return definition;
            }

            if (definition.MinimumName is not null && name.Equals(definition.MinimumName, StringComparison.OrdinalIgnoreCase))
            {
                prefix = CssFeaturePrefix.Minimum;
                return definition;
            }

            if (definition.MaximumName is not null && name.Equals(definition.MaximumName, StringComparison.OrdinalIgnoreCase))
            {
                prefix = CssFeaturePrefix.Maximum;
                return definition;
            }
        }

        return null;
    }
}
