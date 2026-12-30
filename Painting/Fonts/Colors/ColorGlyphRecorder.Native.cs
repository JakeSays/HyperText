using System.Runtime.InteropServices;

namespace HyperText.Painting.Fonts.Colors;

// The functions of HarfBuzz for colorful glyphs. The package "HarfBuzzSharp" contains them, but only in its native library.
internal sealed unsafe partial class ColorGlyphRecorder
{
    private const string LibraryName = "libHarfBuzzSharp";

    [LibraryImport(LibraryName)]
    private static partial nint hb_draw_funcs_create();

    [LibraryImport(LibraryName)]
    private static partial void hb_draw_funcs_set_move_to_func(
        nint functions,
        delegate* unmanaged[Cdecl]<nint, nint, nint, float, float, nint, void> function,
        nint userData,
        nint destroy);

    [LibraryImport(LibraryName)]
    private static partial void hb_draw_funcs_set_line_to_func(
        nint functions,
        delegate* unmanaged[Cdecl]<nint, nint, nint, float, float, nint, void> function,
        nint userData,
        nint destroy);

    [LibraryImport(LibraryName)]
    private static partial void hb_draw_funcs_set_quadratic_to_func(
        nint functions,
        delegate* unmanaged[Cdecl]<nint, nint, nint, float, float, float, float, nint, void> function,
        nint userData,
        nint destroy);

    [LibraryImport(LibraryName)]
    private static partial void hb_draw_funcs_set_cubic_to_func(
        nint functions,
        delegate* unmanaged[Cdecl]<nint, nint, nint, float, float, float, float, float, float, nint, void> function,
        nint userData,
        nint destroy);

    [LibraryImport(LibraryName)]
    private static partial void hb_draw_funcs_set_close_path_func(
        nint functions,
        delegate* unmanaged[Cdecl]<nint, nint, nint, nint, void> function,
        nint userData,
        nint destroy);

    [LibraryImport(LibraryName)]
    private static partial void hb_font_draw_glyph(nint font, uint glyph, nint functions, nint data);

    [LibraryImport(LibraryName)]
    private static partial nint hb_paint_funcs_create();

    [LibraryImport(LibraryName)]
    private static partial void hb_paint_funcs_set_push_transform_func(
        nint functions,
        delegate* unmanaged[Cdecl]<nint, nint, float, float, float, float, float, float, nint, void> function,
        nint userData,
        nint destroy);

    [LibraryImport(LibraryName)]
    private static partial void hb_paint_funcs_set_pop_transform_func(
        nint functions,
        delegate* unmanaged[Cdecl]<nint, nint, nint, void> function,
        nint userData,
        nint destroy);

    [LibraryImport(LibraryName)]
    private static partial void hb_paint_funcs_set_push_clip_glyph_func(
        nint functions,
        delegate* unmanaged[Cdecl]<nint, nint, uint, nint, nint, void> function,
        nint userData,
        nint destroy);

    [LibraryImport(LibraryName)]
    private static partial void hb_paint_funcs_set_push_clip_rectangle_func(
        nint functions,
        delegate* unmanaged[Cdecl]<nint, nint, float, float, float, float, nint, void> function,
        nint userData,
        nint destroy);

    [LibraryImport(LibraryName)]
    private static partial void hb_paint_funcs_set_pop_clip_func(
        nint functions,
        delegate* unmanaged[Cdecl]<nint, nint, nint, void> function,
        nint userData,
        nint destroy);

    [LibraryImport(LibraryName)]
    private static partial void hb_paint_funcs_set_color_func(
        nint functions,
        delegate* unmanaged[Cdecl]<nint, nint, int, uint, nint, void> function,
        nint userData,
        nint destroy);

    [LibraryImport(LibraryName)]
    private static partial void hb_paint_funcs_set_linear_gradient_func(
        nint functions,
        delegate* unmanaged[Cdecl]<nint, nint, nint, float, float, float, float, float, float, nint, void> function,
        nint userData,
        nint destroy);

    [LibraryImport(LibraryName)]
    private static partial void hb_paint_funcs_set_radial_gradient_func(
        nint functions,
        delegate* unmanaged[Cdecl]<nint, nint, nint, float, float, float, float, float, float, nint, void> function,
        nint userData,
        nint destroy);

    [LibraryImport(LibraryName)]
    private static partial void hb_paint_funcs_set_sweep_gradient_func(
        nint functions,
        delegate* unmanaged[Cdecl]<nint, nint, nint, float, float, float, float, nint, void> function,
        nint userData,
        nint destroy);

    [LibraryImport(LibraryName)]
    private static partial void hb_paint_funcs_set_push_group_func(
        nint functions,
        delegate* unmanaged[Cdecl]<nint, nint, nint, void> function,
        nint userData,
        nint destroy);

    [LibraryImport(LibraryName)]
    private static partial void hb_paint_funcs_set_pop_group_func(
        nint functions,
        delegate* unmanaged[Cdecl]<nint, nint, int, nint, void> function,
        nint userData,
        nint destroy);

    [LibraryImport(LibraryName)]
    private static partial void hb_font_paint_glyph(nint font, uint glyph, nint functions, nint data, uint palette, uint textColor);

    [LibraryImport(LibraryName)]
    private static partial uint hb_color_line_get_color_stops(nint colorLine, uint start, uint* count, ColorStop* stops);

    [LibraryImport(LibraryName)]
    private static partial GradientExtend hb_color_line_get_extend(nint colorLine);

    // One color of a gradient, with the layout of "hb_color_stop_t"
    [StructLayout(LayoutKind.Sequential)]
    private struct ColorStop
    {
        public float Offset;
        public int IsTextColor;
        public uint Color;
    }

    // What follows outside of a gradient, with the numbers of "hb_paint_extend_t"
    private enum GradientExtend
    {
        Pad = 0,
        Repeat = 1,
        Reflect = 2,
    }
}
