using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HarfBuzzSharp;
using SkiaSharp;

namespace HyperText.Fonts.Colors;

// Turns the shapes and colors that HarfBuzz reports for a glyph into a picture of Skia. The
// coordinates are those of the font, whose vertical axis points upward.
internal sealed unsafe partial class ColorGlyphRecorder
{
    // The parts of a glyph can be outside its box before they are mixed.
    private static readonly SKRect GroupArea = new(-100_000, -100_000, 100_000, 100_000);

    private static readonly nint OutlineFunctions = CreateOutlineFunctions();
    private static readonly nint PaintFunctions = CreatePaintFunctions();

    private readonly Stack<(SKPictureRecorder Recorder, SKCanvas Parent, bool MixesShapes)> _groups = new();
    private SKCanvas _canvas;

    // Whether the current group contains shapes that do not just cover those below them
    private bool _mixesShapes;

    // The outline that HarfBuzz currently reports
    private SKPath? _outline;

    // The outline that limits the next color. If nothing else follows, Skia can fill it directly,
    // which is much faster than a clip.
    private SKPath? _pendingClip;

    private ColorGlyphRecorder(SKCanvas canvas)
    {
        _canvas = canvas;
    }

    // The box is that of the glyph.
    public static SKPicture Record(Font font, ushort glyph, SKRect box, SKColor textColor)
    {
        const uint UsualPalette = 0;
        using var pictureRecorder = new SKPictureRecorder();
        var recorder = new ColorGlyphRecorder(pictureRecorder.BeginRecording(box));
        var handle = GCHandle.Alloc(recorder);

        // Old versions of HarfBuzz do not report the outer group if the whole glyph consists of
        // shapes that mix with each other. They would then also mix with everything below the
        // glyph.
        recorder.BeginGroup();
        hb_font_paint_glyph(font.Handle, glyph, PaintFunctions, GCHandle.ToIntPtr(handle), UsualPalette, ToNumber(textColor));
        recorder.EndGroup(SKBlendMode.SrcOver);
        handle.Free();
        GC.KeepAlive(font);
        return pictureRecorder.EndRecording();
    }

    private static ColorGlyphRecorder FindRecorder(nint data)
    {
        return (ColorGlyphRecorder)GCHandle.FromIntPtr(data).Target!;
    }

    // The bytes of a color are blue, green, red and alpha, from the highest to the lowest.
    private static uint ToNumber(SKColor color)
    {
        return ((uint)color.Blue << 24) | ((uint)color.Green << 16) | ((uint)color.Red << 8) | color.Alpha;
    }

    private static SKColor ToColor(uint number)
    {
        return new SKColor((byte)(number >> 8), (byte)(number >> 16), (byte)(number >> 24), (byte)number);
    }

    private void Transform(SKMatrix matrix)
    {
        ApplyPendingClip();
        _canvas.Save();
        _canvas.Concat(matrix);
    }

    // HarfBuzz has just reported the outline.
    private void ClipToOutline()
    {
        ApplyPendingClip();
        _pendingClip = _outline;
        _outline = null;
    }

    private void Clip(SKRect rect)
    {
        ApplyPendingClip();
        _canvas.Save();
        _canvas.ClipRect(rect, SKClipOperation.Intersect, true);
    }

    private void ApplyPendingClip()
    {
        if (_pendingClip is null)
        {
            return;
        }

        _canvas.Save();
        _canvas.ClipPath(_pendingClip, SKClipOperation.Intersect, true);
        _pendingClip.Dispose();
        _pendingClip = null;
    }

    private void EndClip()
    {
        if (_pendingClip is null)
        {
            _canvas.Restore();
            return;
        }

        _pendingClip.Dispose();
        _pendingClip = null;
    }

    private void Fill(SKPaint paint)
    {
        paint.IsAntialias = true;
        if (_pendingClip is null)
        {
            _canvas.DrawPaint(paint);
        }
        else
        {
            _canvas.DrawPath(_pendingClip, paint);
        }
    }

    private void Fill(SKShader? shader)
    {
        // An invisible gradient lacks a shader.
        if (shader is null)
        {
            return;
        }

        using var paint = new SKPaint();
        paint.Shader = shader;
        Fill(paint);
    }

    // Skia needs the blend mode at the start of a layer, but HarfBuzz reports it at the end.
    private void BeginGroup()
    {
        ApplyPendingClip();
        var recorder = new SKPictureRecorder();
        _groups.Push((recorder, _canvas, _mixesShapes));
        _canvas = recorder.BeginRecording(GroupArea);
        _mixesShapes = false;
    }

    private void EndGroup(SKBlendMode mode)
    {
        var (recorder, parent, mixesShapes) = _groups.Pop();
        using var picture = recorder.EndRecording();
        recorder.Dispose();
        _canvas = parent;
        Draw(picture, mode);
        _mixesShapes = mixesShapes || mode is not SKBlendMode.SrcOver;
    }

    // Draws the picture of a group. A layer needs much time, and most groups only consist of shapes
    // that cover each other.
    private void Draw(SKPicture picture, SKBlendMode mode)
    {
        if (mode is SKBlendMode.SrcOver && !_mixesShapes)
        {
            _canvas.DrawPicture(picture);
            return;
        }

        // Skia ignores a layer that lacks a paint if it only contains a single picture.
        using var paint = new SKPaint();
        paint.BlendMode = mode;
        _canvas.SaveLayer(paint);
        _canvas.DrawPicture(picture);
        _canvas.Restore();
    }

    // The result is null if a gradient with the colors is invisible.
    private static ColorLine? ReadColors(nint colorLine)
    {
        uint count = 0;
        var stops = new ColorStop[hb_color_line_get_color_stops(colorLine, 0, &count, null)];
        count = (uint)stops.Length;
        fixed (ColorStop* start = stops)
        {
            hb_color_line_get_color_stops(colorLine, 0, &count, start);
        }

        var tileMode = hb_color_line_get_extend(colorLine) switch
        {
            GradientExtend.Pad => SKShaderTileMode.Clamp,
            GradientExtend.Repeat => SKShaderTileMode.Repeat,
            GradientExtend.Reflect => SKShaderTileMode.Mirror,

            // The number comes from the font, and a damaged one can contain any other number.
            _ => SKShaderTileMode.Clamp,
        };
        return ColorLine.Create(
            Array.ConvertAll(stops, static stop => ToColor(stop.Color)),
            Array.ConvertAll(stops, static stop => stop.Offset),
            tileMode);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnMoveTo(nint functions, nint data, nint state, float x, float y, nint userData)
    {
        FindRecorder(data)._outline?.MoveTo(x, y);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnLineTo(nint functions, nint data, nint state, float x, float y, nint userData)
    {
        FindRecorder(data)._outline?.LineTo(x, y);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnQuadraticTo(nint functions, nint data, nint state, float controlX, float controlY, float x, float y, nint userData)
    {
        FindRecorder(data)._outline?.QuadTo(controlX, controlY, x, y);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnCubicTo(
        nint functions,
        nint data,
        nint state,
        float firstX,
        float firstY,
        float secondX,
        float secondY,
        float x,
        float y,
        nint userData)
    {
        FindRecorder(data)._outline?.CubicTo(firstX, firstY, secondX, secondY, x, y);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnClosePath(nint functions, nint data, nint state, nint userData)
    {
        FindRecorder(data)._outline?.Close();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPushTransform(
        nint functions,
        nint data,
        float scaleX,
        float skewY,
        float skewX,
        float scaleY,
        float x,
        float y,
        nint userData)
    {
        FindRecorder(data).Transform(new SKMatrix(scaleX, skewX, x, skewY, scaleY, y, 0, 0, 1));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPopTransform(nint functions, nint data, nint userData)
    {
        FindRecorder(data)._canvas.Restore();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPushClipGlyph(nint functions, nint data, uint glyph, nint font, nint userData)
    {
        var recorder = FindRecorder(data);
        recorder._outline = new SKPath();
        hb_font_draw_glyph(font, glyph, OutlineFunctions, data);
        recorder.ClipToOutline();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPushClipRectangle(nint functions, nint data, float left, float bottom, float right, float top, nint userData)
    {
        FindRecorder(data).Clip(new SKRect(left, bottom, right, top));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPopClip(nint functions, nint data, nint userData)
    {
        FindRecorder(data).EndClip();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnColor(nint functions, nint data, int isTextColor, uint color, nint userData)
    {
        using var paint = new SKPaint();
        paint.Color = ToColor(color);
        FindRecorder(data).Fill(paint);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnLinearGradient(
        nint functions,
        nint data,
        nint colorLine,
        float startX,
        float startY,
        float endX,
        float endY,
        float thirdX,
        float thirdY,
        nint userData)
    {
        using var shader = ReadColors(colorLine)?.CreateLinearShader(new SKPoint(startX, startY), new SKPoint(endX, endY), new SKPoint(thirdX, thirdY));
        FindRecorder(data).Fill(shader);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnRadialGradient(
        nint functions,
        nint data,
        nint colorLine,
        float startX,
        float startY,
        float startRadius,
        float endX,
        float endY,
        float endRadius,
        nint userData)
    {
        using var shader = ReadColors(colorLine)?.CreateRadialShader(new SKPoint(startX, startY), startRadius, new SKPoint(endX, endY), endRadius);
        FindRecorder(data).Fill(shader);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnSweepGradient(nint functions, nint data, nint colorLine, float x, float y, float startAngle, float endAngle, nint userData)
    {
        using var shader = ReadColors(colorLine)
            ?.CreateSweepShader(new SKPoint(x, y), float.RadiansToDegrees(startAngle), float.RadiansToDegrees(endAngle));
        FindRecorder(data).Fill(shader);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPushGroup(nint functions, nint data, nint userData)
    {
        FindRecorder(data).BeginGroup();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPopGroup(nint functions, nint data, int mode, nint userData)
    {
        // Skia has the additional mode "Modulate" before "Screen". All other modes have the same
        // order.
        var blendMode = mode < (int)SKBlendMode.Modulate
            ? (SKBlendMode)mode
            : (SKBlendMode)(mode + 1);

        // The number comes from the font. As in Chrome, a group with an unknown mode is invisible.
        var knownMode = Enum.IsDefined(blendMode)
            ? blendMode
            : SKBlendMode.Dst;
        FindRecorder(data).EndGroup(knownMode);
    }

    private static nint CreateOutlineFunctions()
    {
        var functions = hb_draw_funcs_create();
        hb_draw_funcs_set_move_to_func(functions, &OnMoveTo, 0, 0);
        hb_draw_funcs_set_line_to_func(functions, &OnLineTo, 0, 0);
        hb_draw_funcs_set_quadratic_to_func(functions, &OnQuadraticTo, 0, 0);
        hb_draw_funcs_set_cubic_to_func(functions, &OnCubicTo, 0, 0);
        hb_draw_funcs_set_close_path_func(functions, &OnClosePath, 0, 0);
        return functions;
    }

    private static nint CreatePaintFunctions()
    {
        var functions = hb_paint_funcs_create();
        hb_paint_funcs_set_push_transform_func(functions, &OnPushTransform, 0, 0);
        hb_paint_funcs_set_pop_transform_func(functions, &OnPopTransform, 0, 0);
        hb_paint_funcs_set_push_clip_glyph_func(functions, &OnPushClipGlyph, 0, 0);
        hb_paint_funcs_set_push_clip_rectangle_func(functions, &OnPushClipRectangle, 0, 0);
        hb_paint_funcs_set_pop_clip_func(functions, &OnPopClip, 0, 0);
        hb_paint_funcs_set_color_func(functions, &OnColor, 0, 0);
        hb_paint_funcs_set_linear_gradient_func(functions, &OnLinearGradient, 0, 0);
        hb_paint_funcs_set_radial_gradient_func(functions, &OnRadialGradient, 0, 0);
        hb_paint_funcs_set_sweep_gradient_func(functions, &OnSweepGradient, 0, 0);
        hb_paint_funcs_set_push_group_func(functions, &OnPushGroup, 0, 0);
        hb_paint_funcs_set_pop_group_func(functions, &OnPopGroup, 0, 0);
        return functions;
    }
}
