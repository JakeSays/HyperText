using System;
using System.Collections.Generic;
using System.Text;

namespace Std.Html.Fuzzer;

// Changes the bytes of a message at random. All decisions come from the random number generator, so a generator with the
// same start value produces the same message.
internal sealed class MessageMutator
{
    // Large enough to exceed the limits of the parser, and small enough to run many cases.
    private const int MaximumLength = 256 * 1024;

    // Changes in a short piece of a message affect each other more often.
    private const int MaximumPieceLength = 2 * 1024;

    private const int MaximumRangeLength = 200;
    private const int MaximumInsertedLength = 8;
    private const int MaximumRepeatCount = 20_000;

    private readonly Random _random;
    private readonly List<byte> _bytes;

    public MessageMutator(Random random, Seed seed)
    {
        _random = random;
        var maximumLength = random.Next(2) == 0
            ? MaximumPieceLength
            : MaximumLength;
        var length = Math.Min(seed.Bytes.Length, maximumLength);
        var start = random.Next(seed.Bytes.Length - length + 1);
        _bytes = [.. seed.Bytes.AsSpan(start, length)];
    }

    public byte[] ToArray()
    {
        return [.. _bytes];
    }

    // The other seed is only used to splice two messages.
    public void Apply(Mutation mutation, Seed otherSeed)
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
            case Mutation.InsertMarkup:
                var markup = MarkupPieces.All[_random.Next(MarkupPieces.All.Length)];
                Insert(FindPosition(), Encoding.Latin1.GetBytes(markup));
                break;
            case Mutation.DeleteRange:
                Delete(FindRange());
                break;
            case Mutation.CopyRange:
                Insert(FindPosition(), GetBytes(FindRange()));
                break;
            case Mutation.DeleteTag:
                Delete(FindTag());
                break;
            case Mutation.CopyTag:
                Insert(FindPosition(), GetBytes(FindTag()));
                break;
            case Mutation.RepeatRange:
                RepeatRange();
                break;
            case Mutation.CutOff:
                Delete(FindPosition().._bytes.Count);
                break;
            case Mutation.Splice:
                Splice(otherSeed.Bytes);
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
            ? FindTag()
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

    // Continues with the end of the other message.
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

    // The next tag after a random position, or an empty range.
    private Range FindTag()
    {
        var position = FindPosition();
        var start = _bytes.IndexOf((byte)'<', position);
        if (start < 0)
        {
            return position..position;
        }

        var end = _bytes.IndexOf((byte)'>', start);
        return end < 0
            ? start.._bytes.Count
            : start..(end + 1);
    }
}
