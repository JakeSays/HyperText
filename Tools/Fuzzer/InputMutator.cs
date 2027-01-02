using System;
using System.Collections.Generic;
using System.Text;

namespace HyperText.Fuzzer;

/// <summary>
/// Changes the bytes of the input at random. All decisions come from the random number generator,
/// so a generator with the same start value produces the same input.
/// </summary>
public sealed class InputMutator
{
    // Large enough to exceed the limits of the parsers, and small enough to run many cases.
    private const int MaximumLength = 256 * 1024;

    // Changes in a short piece of the input affect each other more often.
    private const int MaximumPieceLength = 2 * 1024;

    private const int MaximumRangeLength = 200;
    private const int MaximumInsertedLength = 8;
    private const int MaximumRepeatCount = 20_000;

    private readonly Random _random;
    private readonly InputFormat _format;
    private readonly List<byte> _bytes;

    /// <summary>Starts with a random section of a seed.</summary>
    /// <param name="random">The random number generator.</param>
    /// <param name="format">The properties of the language.</param>
    /// <param name="seed">The content of a file.</param>
    public InputMutator(Random random, InputFormat format, byte[] seed)
    {
        _random = random;
        _format = format;
        var maximumLength = random.Next(2) == 0
            ? MaximumPieceLength
            : MaximumLength;
        var length = Math.Min(seed.Length, maximumLength);
        var start = random.Next(seed.Length - length + 1);
        _bytes = [.. seed.AsSpan(start, length)];
    }

    /// <summary>Returns the input with all changes so far.</summary>
    /// <returns>A copy of the bytes.</returns>
    public byte[] ToArray()
    {
        return [.. _bytes];
    }

    /// <summary>Changes the input at a random place.</summary>
    /// <param name="mutation">The kind of the change.</param>
    /// <param name="otherSeed">
    /// The content of another file, which only <see cref="Mutation.Splice" /> uses.
    /// </param>
    public void Apply(Mutation mutation, byte[] otherSeed)
    {
        switch (mutation)
        {
            case Mutation.ChangeByte:
                ChangeByte();
                break;
            case Mutation.InsertBytes:
                var bytes = new byte[_random.Next(1, MaximumInsertedLength + 1)];
                _random.NextBytes(bytes);
                Insert(FindPosition(), bytes);
                break;
            case Mutation.InsertPiece:
                var piece = _format.Pieces[_random.Next(_format.Pieces.Length)];
                Insert(FindPosition(), Encoding.Latin1.GetBytes(piece));
                break;
            case Mutation.DeleteRange:
                Delete(FindRange());
                break;
            case Mutation.CopyRange:
                Insert(FindPosition(), GetBytes(FindRange()));
                break;
            case Mutation.DeletePart:
                Delete(FindPart());
                break;
            case Mutation.CopyPart:
                Insert(FindPosition(), GetBytes(FindPart()));
                break;
            case Mutation.RepeatRange:
                RepeatRange();
                break;
            case Mutation.CutOff:
                Delete(FindPosition().._bytes.Count);
                break;
            case Mutation.Splice:
                Splice(otherSeed);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(mutation), mutation, "The value is not a mutation.");
        }
    }

    private void ChangeByte()
    {
        if (_bytes.Count > 0)
        {
            _bytes[_random.Next(_bytes.Count)] = (byte)_random.Next(byte.MaxValue + 1);
        }
    }

    private void RepeatRange()
    {
        var range = _random.Next(2) == 0
            ? FindPart()
            : FindRange();
        var bytes = GetBytes(range);
        if (bytes.Length == 0)
        {
            return;
        }

        var possibleCount = (MaximumLength - _bytes.Count) / bytes.Length;
        var count = _random.Next(Math.Clamp(possibleCount, 0, MaximumRepeatCount) + 1);
        var repeated = new byte[count * bytes.Length];
        for (var i = 0; i < repeated.Length; i++)
        {
            repeated[i] = bytes[i % bytes.Length];
        }

        Insert(range.End.Value, repeated);
    }

    // Continues with the end of the other input.
    private void Splice(byte[] other)
    {
        Delete(FindPosition().._bytes.Count);
        var start = _random.Next(other.Length + 1);
        Insert(_bytes.Count, other[start..]);
    }

    private void Insert(int position, byte[] bytes)
    {
        var length = Math.Min(bytes.Length, MaximumLength - _bytes.Count);
        _bytes.InsertRange(position, bytes.AsSpan(0, length));
    }

    private void Delete(Range range)
    {
        var start = range.Start.Value;
        _bytes.RemoveRange(start, range.End.Value - start);
    }

    private byte[] GetBytes(Range range)
    {
        return [.. _bytes[range]];
    }

    private int FindPosition()
    {
        return _random.Next(_bytes.Count + 1);
    }

    private Range FindRange()
    {
        var start = FindPosition();
        var length = _random.Next(MaximumRangeLength + 1);
        return start..Math.Min(start + length, _bytes.Count);
    }

    // The next part after a random position, or an empty range.
    private Range FindPart()
    {
        var kind = _random.Next(_format.PartStarts.Length);
        var position = FindPosition();
        var start = _bytes.IndexOf((byte)_format.PartStarts[kind], position);
        if (start < 0)
        {
            return position..position;
        }

        var end = FindPartEnd(start + 1, (byte)_format.PartStarts[kind], (byte)_format.PartEnds[kind]);
        return start..end;
    }

    // A part can contain others of the same kind. The result is the position after the last
    // character.
    private int FindPartEnd(int position, byte startCharacter, byte endCharacter)
    {
        var depth = 1;
        for (var i = position; i < _bytes.Count; i++)
        {
            if (_bytes[i] == endCharacter)
            {
                depth--;
            }
            else if (_bytes[i] == startCharacter)
            {
                depth++;
            }

            if (depth == 0)
            {
                return i + 1;
            }
        }

        return _bytes.Count;
    }
}
