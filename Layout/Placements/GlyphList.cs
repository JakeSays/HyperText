using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Decorations;
using HyperText.Layout.Text;

namespace HyperText.Layout.Placements;

// The glyphs of a text for an application. This is an object, so that several threads can read a
// finished layout.
internal sealed class GlyphList
{
    private const float PartsPerPixel = ShapedText.AdvancePartsPerPixel;

    // The number for marks, which do not stand for a character of the text
    private const int NoCharacter = -1;

    public ImmutableArray<GlyphGroup> Groups { get; }

    public GlyphList(ImmutableArray<GlyphGroup> groups)
    {
        Groups = groups;
    }

    // The origin is the start of the text on the baseline. The number of the first character is
    // that in the text of the block. Parts that lack a font are empty areas.
    public static ImmutableArray<GlyphGroup> Create(ShapedText shape, Vector2 origin, int firstCharacter, PlacementUnits units)
    {
        var groups = ImmutableArray.CreateBuilder<GlyphGroup>(shape.Parts.Length);
        long advance = 0;
        foreach (var part in shape.Parts)
        {
            var run = part.Run;
            var glyphs = part.Glyphs;
            var places = ImmutableArray.CreateBuilder<GlyphPlacement>(glyphs.Length);
            for (var i = 0; i < glyphs.Length; i++)
            {
                var position = units.ConvertPoint(origin + part.FindPlace(i, advance / PartsPerPixel));
                places.Add(new GlyphPlacement(
                    glyphs[i].Index,
                    position,
                    glyphs[i].Advance / PartsPerPixel * units.Scale,
                    part.GetCharacter(i) - firstCharacter));
                advance += glyphs[i].Advance;
            }

            if (run.Font is { } font)
            {
                groups.Add(Create(font, run.WidthScale, run.Pose, origin, places.MoveToImmutable(), units));
            }
        }

        return groups.DrainToImmutable();
    }

    // The origin is the start of the text on its baseline, which is another one than that of the
    // marks.
    public static ImmutableArray<GlyphGroup> Create(PlacedMarks marks, Vector2 origin, PlacementUnits units)
    {
        origin.Y += marks.Distance;
        var places = ImmutableArray.CreateBuilder<GlyphPlacement>(marks.Places.Length);
        foreach (var place in marks.Places)
        {
            places.Add(new GlyphPlacement(marks.Mark.Glyph, units.ConvertPoint(origin + place), 0, NoCharacter));
        }

        return [Create(marks.Mark.Font!, 1, marks.Pose, origin, places.MoveToImmutable(), units)];
    }

    private static GlyphGroup Create(
        RunFont font,
        float widthScale,
        GlyphPose pose,
        Vector2 origin,
        ImmutableArray<GlyphPlacement> glyphs,
        PlacementUnits units)
    {
        Matrix3x2? transform = pose is GlyphPose.Turned
            ? null
            : units.ConvertMatrix(UprightGlyphs.FindTransform(pose, origin), units);
        return new GlyphGroup(font.GlyphFont, font.Size * units.Scale, widthScale, transform, glyphs);
    }
}
