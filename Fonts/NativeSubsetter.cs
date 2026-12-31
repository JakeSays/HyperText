using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HarfBuzzSharp;

namespace HyperText.Fonts;

// The functions of HarfBuzz that create a font from another one. The package "HarfBuzzSharp"
// contains them, but only in its native library.
internal static partial class NativeSubsetter
{
    private const string LibraryName = "libHarfBuzzSharp";

    // The glyphs keep their numbers.
    private const uint RetainNumbers = 0x2;

    // The picture for missing characters stays in the font.
    private const uint RetainMissingGlyph = 0x40;

    // Other forms of the glyphs are not necessary, because the text is shaped already.
    private const uint IgnoreOtherForms = 0x200;

    // The number of the set with the tables that the new font does not contain
    private const int RemovedTables = 3;

    // Creates a font file that only has the outlines of these glyphs. The result is null if this is
    // not possible.
    public static byte[]? CreateSubset(Face face, HashSet<ushort> glyphs)
    {
        var input = hb_subset_input_create_or_fail();
        if (input == 0)
        {
            return null;
        }

        var glyphSet = hb_subset_input_glyph_set(input);
        foreach (var glyph in glyphs)
        {
            hb_set_add(glyphSet, glyph);
        }

        // These tables only matter for shaping.
        var tableSet = hb_subset_input_set(input, RemovedTables);
        hb_set_add(tableSet, BinaryPrimitives.ReadUInt32BigEndian("GSUB"u8));
        hb_set_add(tableSet, BinaryPrimitives.ReadUInt32BigEndian("GPOS"u8));
        hb_set_add(tableSet, BinaryPrimitives.ReadUInt32BigEndian("GDEF"u8));
        hb_subset_input_set_flags(input, RetainNumbers | RetainMissingGlyph | IgnoreOtherForms);
        return CreateFile(face, input);
    }

    // Creates a font file with fixed values for the axes of a variable font. All other axes have
    // their usual values. The result is null if this is not possible.
    public static byte[]? CreateVariant(Face face, SortedDictionary<uint, float> axes)
    {
        var input = hb_subset_input_create_or_fail();
        if (input == 0)
        {
            return null;
        }

        hb_subset_input_keep_everything(input);
        hb_subset_input_pin_all_axes_to_default(input, face.Handle);
        foreach (var (tag, value) in axes)
        {
            // The function limits the value to the range of the axis, and ignores an axis that does
            // not exist.
            hb_subset_input_pin_axis_location(input, face.Handle, tag, value);
        }

        return CreateFile(face, input);
    }

    // Runs the function and destroys its input.
    private static byte[]? CreateFile(Face face, nint input)
    {
        var subset = hb_subset_or_fail(face.Handle, input);
        hb_subset_input_destroy(input);
        GC.KeepAlive(face);
        if (subset == 0)
        {
            return null;
        }

        var blob = hb_face_reference_blob(subset);
        hb_face_destroy(subset);
        var data = hb_blob_get_data(blob, out var length);
        var file = new byte[length];
        if (length > 0)
        {
            Marshal.Copy(data, file, 0, file.Length);
        }

        hb_blob_destroy(blob);
        return length > 0
            ? file
            : null;
    }

    [LibraryImport(LibraryName)]
    private static partial nint hb_subset_input_create_or_fail();

    [LibraryImport(LibraryName)]
    private static partial void hb_subset_input_destroy(nint input);

    [LibraryImport(LibraryName)]
    private static partial nint hb_subset_input_glyph_set(nint input);

    [LibraryImport(LibraryName)]
    private static partial nint hb_subset_input_set(nint input, int kind);

    [LibraryImport(LibraryName)]
    private static partial void hb_subset_input_set_flags(nint input, uint flags);

    [LibraryImport(LibraryName)]
    private static partial void hb_subset_input_keep_everything(nint input);

    [LibraryImport(LibraryName)]
    private static partial int hb_subset_input_pin_all_axes_to_default(nint input, nint face);

    [LibraryImport(LibraryName)]
    private static partial int hb_subset_input_pin_axis_location(nint input, nint face, uint axis, float value);

    [LibraryImport(LibraryName)]
    private static partial nint hb_subset_or_fail(nint face, nint input);

    [LibraryImport(LibraryName)]
    private static partial void hb_set_add(nint set, uint value);

    [LibraryImport(LibraryName)]
    private static partial nint hb_face_reference_blob(nint face);

    [LibraryImport(LibraryName)]
    private static partial void hb_face_destroy(nint face);

    [LibraryImport(LibraryName)]
    private static partial nint hb_blob_get_data(nint blob, out uint length);

    [LibraryImport(LibraryName)]
    private static partial void hb_blob_destroy(nint blob);
}
