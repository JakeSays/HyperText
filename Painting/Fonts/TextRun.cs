using HarfBuzzSharp;

namespace Std.Html.Painting.Fonts;

// A part of a text with the same writing system. Each one needs its own rules for shaping.
internal readonly struct TextRun
{
    public int Start { get; }

    public int End { get; }

    public Script Script { get; }

    // Whether the characters are colorful pictures.
    public bool IsEmoji { get; }

    // Whether the letters appear as small capital ones.
    public bool IsSmall { get; }

    public TextRun(int start, int end, Script script, bool isEmoji, bool isSmall = false)
    {
        Start = start;
        End = end;
        Script = script;
        IsEmoji = isEmoji;
        IsSmall = isSmall;
    }
}
