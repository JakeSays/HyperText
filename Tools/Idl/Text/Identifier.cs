// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System;

namespace HyperText.Idl.Text;

/// <summary>
/// A name and where it was written.
/// </summary>
/// <remarks>
/// Anything named carries one of these rather than a bare string, because a name is the thing a
/// diagnostic most often needs to point at and the declaration's own location is the wrong place:
/// an interface spans its whole body, so reporting a duplicate against it underlines everything
/// except the word that clashed.
///
/// Equality is by text alone, ordinal — two spellings of the same name in different files are the
/// same name, which is what makes this usable as a lookup key.
/// </remarks>
internal sealed class Identifier : IEquatable<Identifier>
{
    public string Text { get; }

    public SourceLocation Location { get; }

    public Identifier(string text, SourceLocation location)
    {
        Text = text;
        Location = location;
    }

    public bool Equals(Identifier? other) =>
        other is not null && string.Equals(Text, other.Text, StringComparison.Ordinal);

    public override bool Equals(object? obj) => Equals(obj as Identifier);

    public override int GetHashCode() => Text.GetHashCode(StringComparison.Ordinal);

    public override string ToString() => Text;

    public static bool operator ==(Identifier? left, Identifier? right) =>
        left?.Equals(right) ?? right is null;

    public static bool operator !=(Identifier? left, Identifier? right) => !(left == right);
}
