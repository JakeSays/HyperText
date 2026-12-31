using System;
using System.Numerics;

namespace HyperText.Layout.Text;

// Some of the glyphs of a run. Lines share the runs of the whole text this way.
internal readonly struct GlyphPart
{
    // How far the characters are behind those of the run. If a text moves within its block, the
    // glyphs stay the same.
    private readonly int _distance;

    public GlyphRun Run { get; }

    public int Start { get; }

    public int Count { get; }

    // The characters of these glyphs can have another distance. "GetCharacter" returns the right
    // ones.
    public ReadOnlySpan<ShapedGlyph> Glyphs => Run.Glyphs.AsSpan(Start, Count);

    public GlyphPart(GlyphRun run)
        : this(run, 0, run.Glyphs.Length, 0)
    {
    }

    private GlyphPart(GlyphRun run, int start, int count, int distance)
    {
        Run = run;
        Start = start;
        Count = count;
        _distance = distance;
    }

    // The first character that a glyph stands for, in the text of the whole block
    public int GetCharacter(int index)
    {
        return Run.Glyphs[Start + index].Character + _distance;
    }

    // The place of a glyph relative to the start of the text on the baseline. The distance is that
    // before the glyph, without its own offset. For upright glyphs in a vertical line, the result
    // has the coordinates of the screen.
    public Vector2 FindPlace(int index, float distance)
    {
        var offset = GetOffset(index);
        return Run is { IsUpright: true, Metrics: { } metrics }
            ? UprightGlyphs.FindPlace(metrics, distance, offset)
            : new Vector2(distance + offset.X, offset.Y);
    }

    // The glyphs for some of the characters. They are always beside each other, because the
    // characters have the order of the text or the opposite one.
    public GlyphPart Slice(int startCharacter, int endCharacter, bool isRightToLeft)
    {
        var left = isRightToLeft
            ? endCharacter
            : startCharacter;
        var right = isRightToLeft
            ? startCharacter
            : endCharacter;
        var first = CountGlyphsBefore(left, isRightToLeft);
        return new GlyphPart(Run, Start + first, CountGlyphsBefore(right, isRightToLeft) - first, _distance);
    }

    // Whether a glyph is on the left side of the place in front of a character.
    public bool IsBefore(int index, int character, bool isRightToLeft)
    {
        return isRightToLeft
            ? GetCharacter(index) >= character
            : GetCharacter(index) < character;
    }

    // The same glyphs for characters at other places of the text
    public GlyphPart Move(int distance)
    {
        return new GlyphPart(Run, Start, Count, _distance + distance);
    }

    // Other glyphs for the same characters. The run only has the glyphs of this part.
    public GlyphPart Replace(GlyphRun run)
    {
        return new GlyphPart(run, 0, run.Glyphs.Length, _distance);
    }

    // Whether both are the same part of the same run.
    public bool HasSameGlyphs(GlyphPart other)
    {
        return Run == other.Run && Start == other.Start && Count == other.Count;
    }

    // Whether two glyphs look the same and need the same room. Their characters do not matter.
    public bool HasEqualGlyph(int index, GlyphPart other, int otherIndex)
    {
        var glyph = Run.Glyphs[Start + index];
        var otherGlyph = other.Run.Glyphs[other.Start + otherIndex];
        var offset = GetOffset(index);
        var otherOffset = other.GetOffset(otherIndex);
        return Run.Font == other.Run.Font
            && glyph.Index == otherGlyph.Index
            && glyph.Advance == otherGlyph.Advance
            && glyph.IsSafeToBreakBefore == otherGlyph.IsSafeToBreakBefore
            && offset.X == otherOffset.X
            && offset.Y == otherOffset.Y;
    }

    // A run can have a million glyphs and as many lines, so this must not look at all of them.
    private int CountGlyphsBefore(int character, bool isRightToLeft)
    {
        var low = 0;
        var high = Count;
        while (low < high)
        {
            var middle = low + ((high - low) / 2);
            if (IsBefore(middle, character, isRightToLeft))
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private GlyphOffset GetOffset(int index)
    {
        return Run.Offsets is { } offsets
            ? offsets[Start + index]
            : default;
    }
}
