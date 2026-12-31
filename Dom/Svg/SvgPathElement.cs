using System;
using System.Collections.Immutable;
using HyperText.Dom.Geometry;

namespace HyperText.Dom.Svg;

public sealed partial class SvgPathElement
{
    private const string PathAttribute = "d";

    // Programs often look for many points of the same path. The measure belongs to the text next to
    // it.
    private SvgPathMeasure? _measure;
    private string? _measuredText;

    /// <summary>
    /// The commands in the <c>d</c> attribute up to the first error. A list that does not start
    /// with the command <c>M</c> is not a path, and setting it removes the attribute.
    /// </summary>
    public ImmutableArray<SvgPathSegment> PathData
    {
        get => SvgPathSegment.ParseList(GetText(PathAttribute));
        set
        {
            var text = value is { IsDefault: false } and [{ Kind: 'M' }, ..]
                ? SvgValues.Join(value)
                : null;
            SetOptionalText(PathAttribute, text);
        }
    }

    /// <summary>Calculates a simple form of the same path.</summary>
    /// <returns>
    /// A list that only contains the commands <c>M</c>, <c>L</c>, <c>C</c> and <c>Z</c>.
    /// </returns>
    public ImmutableArray<SvgPathSegment> GetNormalizedPathData()
    {
        return SvgPathNormalizer.Normalize(PathData);
    }

    /// <summary>Calculates the length of the path in the units of its coordinates.</summary>
    /// <returns>The length, which is 0 for an empty path.</returns>
    public double GetTotalLength()
    {
        return GetMeasure().Length;
    }

    /// <summary>Finds the point at a certain distance along the path.</summary>
    /// <param name="distance">
    /// The distance from the start. A value outside of the path means one of its ends.
    /// </param>
    /// <returns>The point.</returns>
    /// <exception cref="DomException">The path is empty.</exception>
    public DomPoint GetPointAtLength(double distance)
    {
        RequireFinite(distance);
        var measure = GetMeasure();
        return measure.IsEmpty
            ? throw new DomException(DomErrorKind.InvalidState, "The path is empty.")
            : measure.GetPointAtLength(distance);
    }

    /// <summary>Finds the command at a certain distance along the path.</summary>
    /// <param name="distance">
    /// The distance from the start. A value outside of the path means one of its ends.
    /// </param>
    /// <returns>
    /// The command, or null if the path is empty. At the start, this is the first <c>M</c>.
    /// </returns>
    public SvgPathSegment? GetPathSegmentAtLength(double distance)
    {
        RequireFinite(distance);
        var segments = PathData;
        return segments.IsEmpty
            ? null
            : segments[GetMeasure().GetSegmentIndex(distance)];
    }

    private static void RequireFinite(double distance)
    {
        if (!double.IsFinite(distance))
        {
            throw new ArgumentOutOfRangeException(nameof(distance), distance, "The distance must be finite.");
        }
    }

    private SvgPathMeasure GetMeasure()
    {
        var text = GetText(PathAttribute);
        if (_measure is null || text != _measuredText)
        {
            _measure = new SvgPathMeasure(SvgPathSegment.ParseList(text));
            _measuredText = text;
        }

        return _measure;
    }
}
