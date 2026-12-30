using HyperText.Layout.Geometry;

namespace HyperText.Layout.Ruby;

// The free space beside a text that is narrower than its ruby column
internal readonly struct RubyInsets
{
    public LayoutUnit Left { get; }

    public LayoutUnit Right { get; }

    public RubyInsets(LayoutUnit left, LayoutUnit right)
    {
        Left = left;
        Right = right;
    }
}
