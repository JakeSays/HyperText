using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using HarfBuzzSharp;
using SkiaSharp;

namespace HyperText.Fonts;

// The tables of a font file for HarfBuzz, which only reads those that it needs. A table has to stay
// at the same place as long as the face exists: some functions of the library still read it after
// they have returned it.
internal sealed class TableMemory
{
    private readonly SKTypeface _typeface;

    // Several threads can use the same face.
    private readonly Lock _lock = new();
    private readonly Dictionary<uint, Table> _tables = [];

    private TableMemory(SKTypeface typeface)
    {
        _typeface = typeface;
    }

    // Creates the face for a font. The caller has to dispose it, because the library keeps it
    // otherwise.
    public static Face CreateFace(SKTypeface typeface)
    {
        var memory = new TableMemory(typeface);
        return new Face((_, tag) => memory.Read(tag), memory.Release);
    }

    private Blob Read(Tag tag)
    {
        lock (_lock)
        {
            if (!_tables.TryGetValue(tag, out var table))
            {
                table = Load(tag);
                _tables.Add(tag, table);
            }

            return table.Size == 0
                ? Blob.Empty
                : new Blob(table.Data, table.Size, MemoryMode.ReadOnly);
        }
    }

    private Table Load(Tag tag)
    {
        var size = _typeface.GetTableSize(tag);
        if (size == 0)
        {
            return default;
        }

        var data = Marshal.AllocHGlobal(size);
        if (_typeface.TryGetTableData(tag, 0, size, data))
        {
            return new Table(data, size);
        }

        Marshal.FreeHGlobal(data);
        return default;
    }

    private void Release()
    {
        foreach (var table in _tables.Values)
        {
            Marshal.FreeHGlobal(table.Data);
        }

        _tables.Clear();
    }

    private readonly struct Table
    {
        public nint Data { get; }

        public int Size { get; }

        public Table(nint data, int size)
        {
            Data = data;
            Size = size;
        }
    }
}
