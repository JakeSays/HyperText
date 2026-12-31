using System;
using HyperText.Painting.Display;

namespace HyperText.Painting.Recoloring;

// The two colors that replace white and black in a message that lacks a dark design. All others
// follow from them.
internal sealed class DarkPalette : IEquatable<DarkPalette>
{
    public PaintColor Background { get; }

    public PaintColor Text { get; }

    public DarkPalette(PaintColor background, PaintColor text)
    {
        Background = background;
        Text = text;
    }

    public bool Equals(DarkPalette? other)
    {
        return other is not null && Background == other.Background && Text == other.Text;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as DarkPalette);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Background, Text);
    }
}
