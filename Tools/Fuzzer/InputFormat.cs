using System;
using System.Collections.Immutable;

namespace HyperText.Fuzzer;

/// <summary>
/// The properties of a language with which the <see cref="InputMutator" /> creates interesting
/// errors.
/// </summary>
public sealed class InputFormat
{
    /// <summary>
    /// Texts with special rules in the language. Each character stands for one byte.
    /// </summary>
    public ImmutableArray<string> Pieces { get; }

    /// <summary>
    /// The characters at the start of a part, such as "&lt;" for a tag. Each one belongs to the
    /// character at the same place in <see cref="PartEnds" />.
    /// </summary>
    public string PartStarts { get; }

    /// <summary>The characters at the end of a part, such as "&gt;" for a tag.</summary>
    public string PartEnds { get; }

    /// <summary>Creates a format.</summary>
    /// <param name="pieces">Texts with special rules in the language.</param>
    /// <param name="partStarts">The characters at the start of a part.</param>
    /// <param name="partEnds">The characters at the end of a part, in the same order.</param>
    public InputFormat(ImmutableArray<string> pieces, string partStarts, string partEnds)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(partEnds.Length, partStarts.Length);
        Pieces = pieces;
        PartStarts = partStarts;
        PartEnds = partEnds;
    }
}
