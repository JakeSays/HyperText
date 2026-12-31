using System;
using System.Collections.Immutable;

namespace HyperText.Fuzzer;

// What the mutator has to know about a language to create interesting errors.
internal sealed class InputFormat
{
    // Texts with special rules in the language. Each character stands for one byte.
    public ImmutableArray<string> Pieces { get; }

    // The characters at both ends of a part, such as "<" and ">" for a tag. A character in the
    // first text belongs to the one at the same place in the second text.
    public string PartStarts { get; }

    public string PartEnds { get; }

    public InputFormat(ImmutableArray<string> pieces, string partStarts, string partEnds)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(partEnds.Length, partStarts.Length);
        Pieces = pieces;
        PartStarts = partStarts;
        PartEnds = partEnds;
    }
}
