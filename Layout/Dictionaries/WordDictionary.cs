// © 2016 and later: Unicode, Inc. and others.
// License & terms of use: http://www.unicode.org/copyright.html
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Buffers.Binary;
using System.IO;

namespace HyperText.Layout.Dictionaries;

// The words of a language, as a tree of bytes that ICU created. Each byte stands for a character.
internal sealed class WordDictionary
{
    // The header of a file is an array of 32-bit numbers.
    private const int TreeOffsetIndex = 0;
    private const int TypeIndex = 4;
    private const int TransformationIndex = 5;
    private const int TypeMask = 7;
    private const int DistanceTransformation = 0x01000000;
    private const int TransformationMask = 0x7F000000;
    private const int FirstCharacterMask = 0x1FFFFF;

    // The joiners do not belong to the characters of the language, but some words contain them.
    private const char Joiner = '\u200D';
    private const char NonJoiner = '\u200C';
    private const int JoinerByte = 0xFF;
    private const int NonJoinerByte = 0xFE;
    private const int LastByte = 0xFD;

    // A node below the first limit is a branch, one below the second is a sequence of bytes, and
    // all others are values.
    private const int FirstSequence = 0x10;
    private const int FirstValue = 0x20;
    private const int FinalValueFlag = 1;

    // The first bytes of values and distances that continue in the next bytes
    private const int FirstTwoByteValue = 0x51;
    private const int FirstThreeByteValue = 0x6C;
    private const int FourByteValue = 0x7E;
    private const int FirstTwoByteDistance = 0xC0;
    private const int FirstThreeByteDistance = 0xF0;
    private const int FourByteDistance = 0xFE;

    // Longer branches have the form of a binary search.
    private const int MaximumListLength = 5;

    private readonly byte[] _file;
    private readonly int _treeOffset;
    private readonly int _firstCharacter;

    private WordDictionary(byte[] file)
    {
        _file = file;
        _treeOffset = ReadNumber(TreeOffsetIndex);
        var transformation = ReadNumber(TransformationIndex);
        if ((ReadNumber(TypeIndex) & TypeMask) != 0 || (transformation & TransformationMask) != DistanceTransformation)
        {
            throw new InvalidDataException("The file does not contain a dictionary with one byte for each character.");
        }

        _firstCharacter = transformation & FirstCharacterMask;
    }

    // The files are resources of this assembly.
    public static WordDictionary Load(string name)
    {
        using var stream = typeof(WordDictionary).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The resource '{name}' does not exist.");
        var file = new byte[stream.Length];
        stream.ReadExactly(file);
        return new WordDictionary(file);
    }

    // Finds the words at the start of the text, from the shortest to the longest. The result is
    // their number. The last argument gets the number of characters up to the first one that does
    // not fit any word.
    public int FindWords(ReadOnlySpan<char> text, Span<int> lengths, out int prefixLength)
    {
        var count = 0;
        var position = _treeOffset;

        // The number of bytes that still have to follow in a sequence
        var remaining = 0;
        prefixLength = 0;
        foreach (var character in text)
        {
            prefixLength++;
            if (!MoveNext(ref position, ref remaining, FindByte(character)))
            {
                break;
            }

            if (remaining > 0 || _file[position] < FirstValue)
            {
                continue;
            }

            if (count < lengths.Length)
            {
                lengths[count] = prefixLength;
                count++;
            }

            if (IsFinal(_file[position]))
            {
                break;
            }
        }

        return count;
    }

    private static bool IsFinal(int node)
    {
        return (node & FinalValueFlag) != 0;
    }

    private int ReadNumber(int index)
    {
        return BinaryPrimitives.ReadInt32LittleEndian(_file.AsSpan(index * sizeof(int)));
    }

    private int FindByte(char character)
    {
        switch (character)
        {
            case Joiner:
                return JoinerByte;
            case NonJoiner:
                return NonJoinerByte;
            default:
                var distance = character - _firstCharacter;
                return distance is >= 0 and <= LastByte
                    ? distance
                    : JoinerByte;
        }
    }

    // Follows the byte to the next node. Returns false if all words continue in another way.
    private bool MoveNext(ref int position, ref int remaining, int value)
    {
        if (remaining > 0)
        {
            remaining--;
            return _file[position++] == value;
        }

        while (true)
        {
            int node = _file[position];
            position++;
            if (node < FirstSequence)
            {
                return FollowBranch(ref position, node, value);
            }

            if (node < FirstValue)
            {
                remaining = node - FirstSequence;
                return _file[position++] == value;
            }

            if (IsFinal(node))
            {
                return false;
            }

            position += GetValueLength(node);
        }
    }

    private bool FollowBranch(ref int position, int node, int value)
    {
        var length = node;
        if (length == 0)
        {
            length = _file[position];
            position++;
        }

        length++;
        while (length > MaximumListLength)
        {
            var isBefore = value < _file[position];
            position++;
            if (isBefore)
            {
                length /= 2;
                FollowDistance(ref position);
            }
            else
            {
                length -= length / 2;
                position += GetDistanceLength(_file[position]);
            }
        }

        for (; length > 1; length--)
        {
            var isEqual = value == _file[position];
            position++;
            if (isEqual)
            {
                if (!IsFinal(_file[position]))
                {
                    // The value is the distance to the next node.
                    var distance = ReadValue(ref position);
                    position += distance;
                }

                return true;
            }

            position += 1 + GetValueLength(_file[position]);
        }

        return _file[position++] == value;
    }

    // The number of bytes that follow the first one of a value
    private static int GetValueLength(int firstByte)
    {
        return (firstByte >> 1) switch
        {
            < FirstTwoByteValue => 0,
            < FirstThreeByteValue => 1,
            < FourByteValue => 2,
            FourByteValue => 3,
            _ => 4,
        };
    }

    // Reads the value and moves behind it.
    private int ReadValue(ref int position)
    {
        var first = _file[position] >> 1;
        var length = GetValueLength(_file[position]);
        var value = first switch
        {
            < FirstTwoByteValue => first - (FirstValue / 2),
            < FirstThreeByteValue => first - FirstTwoByteValue,
            < FourByteValue => first - FirstThreeByteValue,
            _ => 0,
        };
        return AddBytes(ref position, value, length);
    }

    // The number of bytes of a distance
    private static int GetDistanceLength(int firstByte)
    {
        return firstByte switch
        {
            < FirstTwoByteDistance => 1,
            < FirstThreeByteDistance => 2,
            < FourByteDistance => 3,
            FourByteDistance => 4,
            _ => 5,
        };
    }

    private void FollowDistance(ref int position)
    {
        int first = _file[position];
        var length = GetDistanceLength(first);
        var distance = first switch
        {
            < FirstTwoByteDistance => first,
            < FirstThreeByteDistance => first - FirstTwoByteDistance,
            < FourByteDistance => first - FirstThreeByteDistance,
            _ => 0,
        };
        distance = AddBytes(ref position, distance, length - 1);
        position += distance;
    }

    private int AddBytes(ref int position, int value, int count)
    {
        position++;
        for (var i = 0; i < count; i++)
        {
            value = (value << 8) | _file[position];
            position++;
        }

        return value;
    }
}
