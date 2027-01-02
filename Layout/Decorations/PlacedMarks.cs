using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Text;

namespace HyperText.Layout.Decorations;

// The emphasis marks of a text, which are glyphs with a baseline of their own
internal sealed class PlacedMarks
{
    public EmphasisMark Mark { get; }

    // How the glyphs stand in a vertical line. As in Chrome, marks that are not upright lack the
    // slant of an oblique font there.
    public GlyphPose Pose => IsUpright
        ? Mark.Pose
        : GlyphPose.Turned;

    // The places of the glyphs, relative to the start of the text on the baseline of the marks
    public ImmutableArray<Vector2> Places { get; }

    // The distances of the middle of the first mark and of the last one from the start of the text
    public float Start { get; }

    public float End { get; }

    // The distance between the baselines of the text and of its marks. A negative one is upward.
    public float Distance { get; }

    private bool IsUpright => Mark.Pose is GlyphPose.Upright or GlyphPose.UprightSlanted;

    // The middles are the distances of the marks from the start of the text. There is at least one.
    public PlacedMarks(EmphasisMark mark, List<float> middles, float letterSpacing, float distance)
    {
        Mark = mark;
        Distance = distance;
        Start = middles[0];
        End = middles[^1];
        var places = ImmutableArray.CreateBuilder<Vector2>(middles.Count);
        foreach (var middle in middles)
        {
            var place = IsUpright
                ? UprightGlyphs.FindPlace(mark.FontMetrics!, middle, new GlyphOffset(-mark.Center.X, -mark.Center.Y))
                : new Vector2(middle - mark.Center.X - (letterSpacing / 2), 0);
            places.Add(place);
        }

        Places = places.MoveToImmutable();
    }
}
