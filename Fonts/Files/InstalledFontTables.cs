using SkiaSharp;

namespace HyperText.Fonts.Files;

// Reads the tables of an installed font through Skia.
internal static class InstalledFontTables
{
    // The tables for the axes and the palettes. Of the outlines, only their existence is known,
    // because they can be large.
    public static FontTables ReadDescription(SKTypeface typeface)
    {
        var tables = new FontTables();
        AddTable(typeface, tables, FontTableKind.VariationAxes);
        AddTable(typeface, tables, FontTableKind.ColorPalettes);
        foreach (var kind in (FontTableKind[])[FontTableKind.OutlineVariations, FontTableKind.CompactVariableOutlines])
        {
            if (typeface.GetTableSize((uint)kind) > 0)
            {
                tables.SetTable(kind, default);
            }
        }

        return tables;
    }

    // Reads the complete font.
    public static FontTables ReadAll(SKTypeface typeface)
    {
        var tables = new FontTables();
        foreach (var tag in typeface.GetTableTags())
        {
            AddTable(typeface, tables, (FontTableKind)tag);
        }

        return tables;
    }

    // The number of the style that the system has chosen from a variable font, or zero if Skia does
    // not return it.
    public static int FindInstance(SKTypeface typeface)
    {
        // The lower half is the number of the font in a file with several ones.
        const int InstanceShift = 16;
        using var stream = typeface.OpenStream(out var index);
        return index >> InstanceShift;
    }

    private static void AddTable(SKTypeface typeface, FontTables tables, FontTableKind kind)
    {
        if (typeface.TryGetTableData((uint)kind, out var table))
        {
            tables.SetTable(kind, table);
        }
    }
}
