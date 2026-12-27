using System;

namespace Std.Html.Layout.Text;

// Some of the glyphs of a run. Lines share the runs of the whole text this way.
internal readonly struct GlyphPart
{
    // How far the characters are behind those of the run. If a text moves within its block, the glyphs stay the same.
    private readonly int _distance;

    public GlyphRun Run { get; }

    public int Start { get; }

    public int Count { get; }

    // The characters of these glyphs can have another distance. "GetCharacter" returns the right ones.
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

    // The glyphs for some of the characters. They are always beside each other.
    public GlyphPart Slice(int startCharacter, int endCharacter)
    {
        var first = 0;
        while (first < Count && (GetCharacter(first) < startCharacter || GetCharacter(first) >= endCharacter))
        {
            first++;
        }

        var last = Count;
        while (last > first && (GetCharacter(last - 1) < startCharacter || GetCharacter(last - 1) >= endCharacter))
        {
            last--;
        }

        return new GlyphPart(Run, Start + first, last - first, _distance);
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

    private GlyphOffset GetOffset(int index)
    {
        return Run.Offsets is { } offsets
            ? offsets[Start + index]
            : default;
    }
}
