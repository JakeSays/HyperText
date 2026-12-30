using System.Collections.Immutable;

namespace HyperText.Painting.Fonts.Files;

// A property of a variable font with any value in a range, such as its weight
internal sealed class FontAxis
{
    // The name with four letters as a number, for example that of "wght"
    public uint Tag { get; }

    public float Minimum { get; }

    public float Default { get; }

    public float Maximum { get; }

    private FontAxis(uint tag, float minimum, float usualValue, float maximum)
    {
        Tag = tag;
        Minimum = minimum;
        Default = usualValue;
        Maximum = maximum;
    }

    // The result is empty if the font is not variable, or if its table is damaged.
    public static ImmutableArray<FontAxis> ReadAll(FontTables tables)
    {
        const int EntrySize = 20;
        const int UnusedEntrySize = 4;
        var hasVariations = tables.Contains(FontTableKind.OutlineVariations) || tables.Contains(FontTableKind.CompactVariableOutlines);
        var table = tables.GetTable(FontTableKind.VariationAxes);
        if (!hasVariations || table.IsEmpty)
        {
            return [];
        }

        var reader = new FontReader(table);
        reader.Skip(sizeof(uint));
        int start = reader.ReadUInt16();
        reader.Skip(sizeof(ushort));
        int count = reader.ReadUInt16();
        int size = reader.ReadUInt16();
        reader.Skip(start - reader.Position);
        if (reader.IsDamaged || size != EntrySize)
        {
            return [];
        }

        var axes = ImmutableArray.CreateBuilder<FontAxis>();
        for (var i = 0; i < count && !reader.IsDamaged; i++)
        {
            var axis = new FontAxis(reader.ReadUInt32(), reader.ReadFixed(), reader.ReadFixed(), reader.ReadFixed());
            reader.Skip(UnusedEntrySize);
            if (axis.Minimum <= axis.Maximum)
            {
                axes.Add(axis);
            }
        }

        return reader.IsDamaged
            ? []
            : axes.DrainToImmutable();
    }

    // The values of all axes for one of the styles that the font defines, such as "Bold". The first style has the number one. The result is empty
    // if the font does not have the style.
    public static ImmutableArray<float> ReadInstance(FontTables tables, int number)
    {
        // The number of the name, and the flags
        const int InstanceHeaderSize = 4;
        var reader = new FontReader(tables.GetTable(FontTableKind.VariationAxes));
        reader.Skip(sizeof(uint));
        int start = reader.ReadUInt16();
        reader.Skip(sizeof(ushort));
        int axisCount = reader.ReadUInt16();
        int axisSize = reader.ReadUInt16();
        int instanceCount = reader.ReadUInt16();
        int instanceSize = reader.ReadUInt16();
        if (reader.IsDamaged || number < 1 || number > instanceCount)
        {
            return [];
        }

        reader.Skip(start + ((long)axisCount * axisSize) + ((number - 1L) * instanceSize) + InstanceHeaderSize - reader.Position);
        var values = ImmutableArray.CreateBuilder<float>(axisCount);
        for (var i = 0; i < axisCount; i++)
        {
            values.Add(reader.ReadFixed());
        }

        return reader.IsDamaged
            ? []
            : values.MoveToImmutable();
    }
}
