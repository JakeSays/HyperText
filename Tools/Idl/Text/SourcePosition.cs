// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Text;

/// <summary>
/// A point in a source document. <see cref="Offset"/> is what the code works with;
/// <see cref="Line"/> and <see cref="Column"/> are carried alongside it because the lexer knows
/// them for free as it walks, and recovering them later means rescanning.
/// </summary>
/// <remarks>
/// A point has no length. The extent of a token is the distance between its start and end, so
/// length lives there rather than being stored — and possibly disagreed about — in both endpoints.
/// A value type because two of these ride on every token.
/// </remarks>
internal readonly struct SourcePosition
{
    /// <summary>Characters from the start of the document, zero-based.</summary>
    public int Offset { get; }

    /// <summary>One-based, so it matches what an editor shows.</summary>
    public int Line { get; }

    /// <summary>One-based, in characters rather than display columns.</summary>
    public int Column { get; }

    /// <summary>
    /// No point at all, for something to report that did not happen at one — a file that could not
    /// be read has no line to blame.
    /// </summary>
    public static SourcePosition Invalid { get; } = new(-1, -1, -1);

    /// <summary>
    /// Whether this points somewhere. A zero-initialized value is not valid either: offset 0 is a
    /// real place, but line and column count from one, so all-zeroes is a position nobody set.
    /// </summary>
    public bool IsValid => Offset >= 0 && Line >= 1 && Column >= 1;

    public SourcePosition(int offset, int line, int column)
    {
        Offset = offset;
        Line = line;
        Column = column;
    }

    public override string ToString() => IsValid
        ? $"{Line}:{Column}"
        : "<unknown>";
}
