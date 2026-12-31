using System.Collections.Immutable;
using HyperText.Style.Values;

namespace HyperText.Layout.Decorations;

// An item of a line, for the search for texts with the same line below, above or through them
internal readonly struct DecoratedText
{
    public DecoratedTextKind Kind { get; }

    // The object that the text belongs to. A long text is in several items.
    public object? Owner { get; }

    public ImmutableArray<TextDecoration> Decorations { get; }

    // The length in the direction of the line
    public float Length { get; }

    // The number of the line
    public int Line { get; }

    public bool IsMember => Kind is DecoratedTextKind.Text or DecoratedTextKind.LineBreak;

    // Whether the series can continue here or ends here.
    public bool IsLeaf => IsMember || Kind is DecoratedTextKind.Box;

    public DecoratedText(DecoratedTextKind kind, object owner, ImmutableArray<TextDecoration> decorations, float length, int line)
    {
        Kind = kind;
        Owner = owner;
        Decorations = decorations;
        Length = length;
        Line = line;
    }

    public bool HasDecoration(int index, TextDecoration decoration)
    {
        return index < Decorations.Length && Decorations[index].HasSameLook(decoration);
    }
}
