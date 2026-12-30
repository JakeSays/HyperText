using HarfBuzzSharp;

namespace HyperText.Painting.Fonts;

// A part of a text with the same writing system. Each one needs its own rules for shaping.
internal readonly struct TextRun
{
    public int Start { get; }

    public int End { get; }

    public Script Script { get; }

    // Whether the characters are colorful pictures.
    public bool IsEmoji { get; }

    // Whether the characters follow each other from the top to the bottom, in a vertical line.
    public bool IsUpright { get; }

    public TextRun(int start, int end, Script script, bool isEmoji, bool isUpright = false)
    {
        Start = start;
        End = end;
        Script = script;
        IsEmoji = isEmoji;
        IsUpright = isUpright;
    }

    // Some of the characters in another orientation
    public TextRun Slice(int start, int end, bool isUpright)
    {
        return new TextRun(start, end, Script, IsEmoji, isUpright);
    }
}
