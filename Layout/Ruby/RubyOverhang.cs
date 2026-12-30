using HyperText.Layout.Geometry;

namespace HyperText.Layout.Ruby;

// How far an annotation that is wider than its base text hangs over the text before and after it
internal readonly struct RubyOverhang
{
    public LayoutUnit Start { get; }

    public LayoutUnit End { get; }

    public RubyOverhang(LayoutUnit start, LayoutUnit end)
    {
        Start = start;
        End = end;
    }
}
