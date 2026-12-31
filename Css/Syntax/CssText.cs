using System;

namespace HyperText.Css.Syntax;

// A part of a string. In most cases that is the style sheet itself, so that a token does not need a
// string of its own.
internal readonly struct CssText : IEquatable<CssText>
{
    private readonly string? _source;
    private readonly int _start;

    public int Length { get; }

    public ReadOnlySpan<char> Span => _source.AsSpan(_start, Length);

    public CssText(string source)
        : this(source, 0, source.Length)
    {
    }

    public CssText(string source, int start, int length)
    {
        _source = source;
        _start = start;
        Length = length;
    }

    // Compares the characters. The place in the source does not matter.
    public bool Equals(CssText other)
    {
        return Span.SequenceEqual(other.Span);
    }

    public override bool Equals(object? other)
    {
        return other is CssText text && Equals(text);
    }

    public override int GetHashCode()
    {
        return string.GetHashCode(Span);
    }

    public override string ToString()
    {
        return Span.ToString();
    }
}
