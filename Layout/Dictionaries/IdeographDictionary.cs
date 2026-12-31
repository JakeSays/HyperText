// © 2016 and later: Unicode, Inc. and others.
// License & terms of use: http://www.unicode.org/copyright.html
// Modifications Copyright (c) Jake Helfert.

using System;
using System.IO;
using System.Runtime.InteropServices;

namespace HyperText.Layout.Dictionaries;

// The words of Chinese and Japanese, as a tree of 16-bit units that ICU created. Each word has a
// cost, which is low for frequent words.
internal sealed class IdeographDictionary
{
    private const string ResourceName = "cjdict.dict";

    // The header of the file is an array of 32-bit numbers.
    private const int TreeOffsetIndex = 0;
    private const int TypeIndex = 4;
    private const int TypeMask = 7;
    private const int WideType = 1;

    // A node below the first limit is a branch, and one below the second is a sequence of units.
    // All others are values.
    private const int FirstSequence = 0x30;
    private const int FirstValue = 0x40;
    private const int FinalValueFlag = 0x8000;

    // A value in the middle of a word shares its unit with the node after it.
    private const int NodeMask = FirstValue - 1;
    private const int NodeValueShift = 6;
    private const int NodeValueMask = 0x7FC0;
    private const int FirstTwoUnitNodeValue = 0x4040;
    private const int ThreeUnitNodeValue = 0x7FC0;
    private const int NodeValueHighShift = 10;

    // The first units of values and distances that continue in the next units
    private const int FirstTwoUnitValue = 0x4000;
    private const int ThreeUnitValue = 0x7FFF;
    private const int FirstTwoUnitDistance = 0xFC00;
    private const int ThreeUnitDistance = 0xFFFF;
    private const int UnitBits = 16;

    // Longer branches have the form of a binary search.
    private const int MaximumListLength = 5;

    private static readonly Lazy<IdeographDictionary> LazyInstance = new(static () => new IdeographDictionary());

    private readonly ushort[] _units;

    public static IdeographDictionary Instance => LazyInstance.Value;

    private IdeographDictionary()
    {
        using var stream = typeof(IdeographDictionary).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The resource '{ResourceName}' does not exist.");
        var header = new int[TypeIndex + 1];
        stream.ReadExactly(MemoryMarshal.AsBytes(header.AsSpan()));
        if ((header[TypeIndex] & TypeMask) != WideType)
        {
            throw new InvalidDataException("The file does not contain a dictionary with 16-bit units.");
        }

        stream.Position = header[TreeOffsetIndex];
        _units = new ushort[(stream.Length - stream.Position) / sizeof(ushort)];
        stream.ReadExactly(MemoryMarshal.AsBytes(_units.AsSpan()));
    }

    // Finds the words at the start of the text with their costs, from the shortest to the longest.
    // The result is their number.
    public int FindWords(ReadOnlySpan<char> text, Span<int> lengths, Span<int> costs)
    {
        var count = 0;
        var position = 0;

        // The number of units that still have to follow in a sequence
        var remaining = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (!MoveNext(ref position, ref remaining, text[i]))
            {
                break;
            }

            var node = _units[position];
            if (remaining > 0 || node < FirstValue)
            {
                continue;
            }

            lengths[count] = i + 1;
            costs[count] = GetValue(position);
            count++;
            if (IsFinal(node) || count == lengths.Length)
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

    // The value of a node, which can be at the end of a word or in the middle of a longer one
    private int GetValue(int position)
    {
        int node = _units[position];
        if (IsFinal(node))
        {
            position++;
            return ReadValue(ref position, node & ~FinalValueFlag);
        }

        return node switch
        {
            < FirstTwoUnitNodeValue => (node >> NodeValueShift) - 1,
            < ThreeUnitNodeValue => (((node & NodeValueMask) - FirstTwoUnitNodeValue) << NodeValueHighShift) | _units[position + 1],
            _ => (_units[position + 1] << UnitBits) | _units[position + 2],
        };
    }

    // Reads the rest of a value after its first unit.
    private int ReadValue(ref int position, int first)
    {
        switch (first)
        {
            case < FirstTwoUnitValue:
                return first;
            case < ThreeUnitValue:
                position++;
                return ((first - FirstTwoUnitValue) << UnitBits) | _units[position - 1];
            default:
                position += 2;
                return (_units[position - 2] << UnitBits) | _units[position - 1];
        }
    }

    // Follows the unit to the next node. Returns false if all words continue in another way.
    private bool MoveNext(ref int position, ref int remaining, int unit)
    {
        if (remaining > 0)
        {
            remaining--;
            return _units[position++] == unit;
        }

        int node = _units[position];
        position++;
        while (true)
        {
            if (node < FirstSequence)
            {
                return FollowBranch(ref position, node, unit);
            }

            if (node < FirstValue)
            {
                remaining = node - FirstSequence;
                return _units[position++] == unit;
            }

            if (IsFinal(node))
            {
                return false;
            }

            position += node switch
            {
                < FirstTwoUnitNodeValue => 0,
                < ThreeUnitNodeValue => 1,
                _ => 2,
            };
            node &= NodeMask;
        }
    }

    private bool FollowBranch(ref int position, int node, int unit)
    {
        var length = node;
        if (length == 0)
        {
            length = _units[position];
            position++;
        }

        length++;
        while (length > MaximumListLength)
        {
            var isBefore = unit < _units[position];
            position++;
            var distance = ReadDistance(ref position);
            if (isBefore)
            {
                length /= 2;
                position += distance;
            }
            else
            {
                length -= length / 2;
            }
        }

        for (; length > 1; length--)
        {
            var isEqual = unit == _units[position];
            position++;
            int first = _units[position];
            if (isEqual && IsFinal(first))
            {
                return true;
            }

            position++;
            var distance = ReadValue(ref position, first & ~FinalValueFlag);
            if (isEqual)
            {
                // The value is the distance to the next node.
                position += distance;
                return true;
            }
        }

        return _units[position++] == unit;
    }

    private int ReadDistance(ref int position)
    {
        int first = _units[position];
        position++;
        switch (first)
        {
            case < FirstTwoUnitDistance:
                return first;
            case < ThreeUnitDistance:
                position++;
                return ((first - FirstTwoUnitDistance) << UnitBits) | _units[position - 1];
            default:
                position += 2;
                return (_units[position - 2] << UnitBits) | _units[position - 1];
        }
    }
}
