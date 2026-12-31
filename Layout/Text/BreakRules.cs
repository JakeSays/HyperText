// © 2016 and later: Unicode, Inc. and others.
// License & terms of use: http://www.unicode.org/copyright.html
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Buffers;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace HyperText.Layout.Text;

// Finds the places in a text where a line or word can end. The rules are state machines that ICU
// compiled from the Unicode standard, so the results are the same as in browsers.
internal sealed class BreakRules
{
    // The header of a file is an array of these 32-bit numbers.
    private const uint Signature = 0xB1A0;
    private const int StateTableIndex = 4;
    private const int TrieIndex = 8;

    // A table of states starts with these 32-bit numbers.
    private const int RowLengthIndex = 1;
    private const int LookAheadSizeIndex = 3;
    private const int FlagsIndex = 4;
    private const int TableHeaderSize = 20;
    private const int StartConditionFlag = 2;
    private const int SmallRowsFlag = 4;

    // Each row starts with these values, and the next states for all categories follow.
    private const int AcceptingColumn = 0;
    private const int LookAheadColumn = 1;
    private const int TagColumn = 2;
    private const int FirstStateColumn = 3;

    private const int StopState = 0;
    private const int StartState = 1;
    private const int EndOfTextCategory = 1;
    private const int StartOfTextCategory = 2;
    private const int UnconditionalAcceptance = 1;

    // The tree that maps characters to categories
    private const int TrieHeaderSize = 16;
    private const int FastShift = 6;
    private const int FastMask = 0x3F;
    private const int FastIndexLength = 0x400;
    private const int OmittedIndexLength = 4;
    private const int FirstShift = 14;
    private const int SecondShift = 9;
    private const int ThirdShift = 4;
    private const int IndexMask = 0x1F;
    private const int SmallDataMask = 0xF;
    private const int HighValueDistance = 2;
    private const int DataLengthOptionMask = 0xF000;
    private const int DataLengthOptionShift = 4;
    private const int ValueWidthMask = 7;
    private const int EightBitValues = 2;
    private const int LongIndexFlag = 0x8000;

    private readonly int[] _lookAheadMatches;
    private readonly ushort[] _rows;
    private readonly int _rowLength;
    private readonly bool _hasStartCondition;
    private readonly ushort[] _trieIndex;
    private readonly ushort[] _trieData;
    private readonly int _highStart;

    private BreakRules(byte[] file)
    {
        var numbers = MemoryMarshal.Cast<byte, uint>(file);
        if (numbers[0] != Signature)
        {
            throw new InvalidDataException("The file does not contain break rules.");
        }

        var tableOffset = (int)numbers[StateTableIndex];
        var table = file.AsSpan(tableOffset, (int)numbers[StateTableIndex + 1]);
        var header = MemoryMarshal.Cast<byte, int>(table[..TableHeaderSize]);
        var stateCount = header[0];
        var rowSize = header[RowLengthIndex];
        var flags = header[FlagsIndex];
        _hasStartCondition = (flags & StartConditionFlag) != 0;
        _lookAheadMatches = new int[header[LookAheadSizeIndex]];
        var rows = table[TableHeaderSize..];
        if ((flags & SmallRowsFlag) != 0)
        {
            _rowLength = rowSize;
            _rows = new ushort[stateCount * rowSize];
            for (var i = 0; i < _rows.Length; i++)
            {
                _rows[i] = rows[i];
            }
        }
        else
        {
            _rowLength = rowSize / sizeof(ushort);
            _rows = MemoryMarshal.Cast<byte, ushort>(rows[..(stateCount * rowSize)]).ToArray();
        }

        var trie = file.AsSpan((int)numbers[TrieIndex], (int)numbers[TrieIndex + 1]);
        var trieHeader = MemoryMarshal.Cast<byte, ushort>(trie[..TrieHeaderSize]);
        var options = trieHeader[2];
        var indexLength = trieHeader[3];
        var dataLength = ((options & DataLengthOptionMask) << DataLengthOptionShift) | trieHeader[4];
        _highStart = trieHeader[7] << SecondShift;
        _trieIndex = MemoryMarshal.Cast<byte, ushort>(trie.Slice(TrieHeaderSize, indexLength * sizeof(ushort))).ToArray();
        var data = trie[(TrieHeaderSize + (indexLength * sizeof(ushort)))..];
        if ((options & ValueWidthMask) == EightBitValues)
        {
            _trieData = new ushort[dataLength];
            for (var i = 0; i < dataLength; i++)
            {
                _trieData[i] = data[i];
            }
        }
        else
        {
            _trieData = MemoryMarshal.Cast<byte, ushort>(data[..(dataLength * sizeof(ushort))]).ToArray();
        }
    }

    // The files are resources of this assembly.
    public static BreakRules Load(string name)
    {
        using var stream = typeof(BreakRules).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The resource '{name}' does not exist.");
        var file = new byte[stream.Length];
        stream.ReadExactly(file);
        return new BreakRules(file);
    }

    // Finds the first break after the start, which has to be a break itself. The tag stands for the
    // kind of rule that matched.
    public int FindNext(ReadOnlySpan<char> text, int start, out int tag)
    {
        tag = 0;
        if (start >= text.Length)
        {
            return text.Length;
        }

        Array.Fill(_lookAheadMatches, -1);
        var result = start;
        var position = start;
        var state = StartState;
        var category = 0;
        var isPreset = _hasStartCondition;
        if (isPreset)
        {
            category = StartOfTextCategory;
        }

        var character = ReadCharacter(text, ref position);
        var firstEnd = position;
        var isAtEnd = false;
        while (true)
        {
            if (!isPreset && !isAtEnd)
            {
                category = FindCategory(character);
            }

            state = _rows[(state * _rowLength) + FirstStateColumn + category];
            var row = _rows.AsSpan(state * _rowLength, FirstStateColumn);
            var accepting = row[AcceptingColumn];
            if (accepting == UnconditionalAcceptance)
            {
                if (!isPreset)
                {
                    result = position;
                }

                tag = row[TagColumn];
            }
            else if (accepting > UnconditionalAcceptance && _lookAheadMatches[accepting] >= 0)
            {
                tag = row[TagColumn];
                return _lookAheadMatches[accepting];
            }

            var lookAhead = row[LookAheadColumn];
            if (lookAhead > UnconditionalAcceptance)
            {
                _lookAheadMatches[lookAhead] = position;
            }

            if (state == StopState || isAtEnd)
            {
                break;
            }

            if (isPreset)
            {
                isPreset = false;
            }
            else if (position < text.Length)
            {
                character = ReadCharacter(text, ref position);
            }
            else
            {
                // The end of the text is a category of its own.
                isAtEnd = true;
                category = EndOfTextCategory;
            }
        }

        if (result != start)
        {
            return result;
        }

        tag = 0;
        return firstEnd;
    }

    private static int ReadCharacter(ReadOnlySpan<char> text, ref int position)
    {
        if (Rune.DecodeFromUtf16(text[position..], out var rune, out var length) is OperationStatus.Done)
        {
            position += length;
            return rune.Value;
        }

        // A half of a pair stands for itself.
        var character = text[position];
        position++;
        return character;
    }

    private int FindCategory(int character)
    {
        if (character <= char.MaxValue)
        {
            return _trieData[_trieIndex[character >> FastShift] + (character & FastMask)];
        }

        if (character >= _highStart)
        {
            return _trieData[^HighValueDistance];
        }

        var first = (character >> FirstShift) + FastIndexLength - OmittedIndexLength;
        int thirdBlock = _trieIndex[_trieIndex[first] + ((character >> SecondShift) & IndexMask)];
        var third = (character >> ThirdShift) & IndexMask;
        int dataBlock;
        if ((thirdBlock & LongIndexFlag) == 0)
        {
            dataBlock = _trieIndex[thirdBlock + third];
        }
        else
        {
            // The indexes have 18 bits. The upper two bits of eight of them share one number.
            const int GroupMask = 7;
            const int GroupShift = 3;
            const int UpperBits = 0x30000;
            thirdBlock = (thirdBlock & ~LongIndexFlag) + (third & ~GroupMask) + (third >> GroupShift);
            third &= GroupMask;
            dataBlock = (_trieIndex[thirdBlock] << (2 + (2 * third))) & UpperBits;
            dataBlock |= _trieIndex[thirdBlock + 1 + third];
        }

        return _trieData[dataBlock + (character & SmallDataMask)];
    }
}
