// TableGenerator produced this file from SvgKeywords.txt. Change that file and run the tool again.

namespace Std.Html.Dom.Svg;

// The keywords have the same order as the values of the enum.
internal static class SvgKeywords
{
    public static SvgKeywordSet<SvgUnits> Units { get; } = new(
        "userSpaceOnUse", "objectBoundingBox");

    public static SvgKeywordSet<SvgSpreadMethod> SpreadMethod { get; } = new(
        "pad", "reflect", "repeat");

    public static SvgKeywordSet<SvgMarkerUnits> MarkerUnits { get; } = new(
        "userSpaceOnUse", "strokeWidth");

    public static SvgKeywordSet<SvgLengthAdjustment> LengthAdjustment { get; } = new(
        "spacing", "spacingAndGlyphs");

    public static SvgKeywordSet<SvgTextPathMethod> TextPathMethod { get; } = new(
        "align", "stretch");

    public static SvgKeywordSet<SvgTextPathSpacing> TextPathSpacing { get; } = new(
        "auto", "exact");

    public static SvgKeywordSet<SvgTextPathSide> TextPathSide { get; } = new(
        "left", "right");

    public static SvgKeywordSet<SvgBlendMode> BlendMode { get; } = new(
        "normal", "multiply", "screen", "darken", "lighten", "overlay", "color-dodge", "color-burn", "hard-light",
        "soft-light", "difference", "exclusion", "hue", "saturation", "color", "luminosity");

    public static SvgKeywordSet<SvgColorMatrixKind> ColorMatrixKind { get; } = new(
        "matrix", "saturate", "hueRotate", "luminanceToAlpha");

    public static SvgKeywordSet<SvgTransferFunctionKind> TransferFunctionKind { get; } = new(
        "identity", "table", "discrete", "linear", "gamma");

    public static SvgKeywordSet<SvgCompositeOperator> CompositeOperator { get; } = new(
        "over", "in", "out", "atop", "xor", "lighter", "arithmetic");

    public static SvgKeywordSet<SvgEdgeMode> EdgeMode { get; } = new(
        "duplicate", "wrap", "none");

    public static SvgKeywordSet<SvgColorChannel> ColorChannel { get; } = new(
        "R", "G", "B", "A");

    public static SvgKeywordSet<SvgMorphologyOperator> MorphologyOperator { get; } = new(
        "erode", "dilate");

    public static SvgKeywordSet<SvgTurbulenceKind> TurbulenceKind { get; } = new(
        "fractalNoise", "turbulence");

    public static SvgKeywordSet<SvgStitching> Stitching { get; } = new(
        "stitch", "noStitch");
}
