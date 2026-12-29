// Copyright (C) 2012 Adobe Systems Incorporated. All rights reserved.
//
// Redistribution and use in source and binary forms, with or without
// modification, are permitted provided that the following conditions
// are met:
//
// 1. Redistributions of source code must retain the above
//    copyright notice, this list of conditions and the following
//    disclaimer.
// 2. Redistributions in binary form must reproduce the above
//    copyright notice, this list of conditions and the following
//    disclaimer in the documentation and/or other materials
//    provided with the distribution.
//
// THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS
// "AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT
// LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS
// FOR A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE
// COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT,
// INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES
// (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR
// SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION)
// HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT,
// STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE)
// ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED
// OF THE POSSIBILITY OF SUCH DAMAGE.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using SkiaSharp;
using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Css.Shapes;
using Std.Html.Css.Values;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Floats;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Painting.Backgrounds;
using Std.Html.Painting.Boxes;
using Std.Html.Painting.Display;
using Std.Html.Painting.Effects;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Images;
using Std.Html.Painting.Pages;
using Std.Html.Painting.Skia;
using Std.Html.Style.Values;

namespace Std.Html.Painting.Floats;

// Creates the shapes of floating boxes from the property "shape-outside". Each box keeps its shape, because its lines have several layouts.
internal sealed class FloatShapeCreator : FloatShapeFactory
{
    private readonly RenderingLimits _limits;
    private readonly ConditionalWeakTable<LayoutBox, KnownShape> _shapes = [];

    public FloatShapeCreator(RenderingLimits limits)
    {
        _limits = limits;
    }

    public override FloatShape? Create(FloatShapeSource source)
    {
        if (_shapes.TryGetValue(source.Box, out var known) && known.Source.Equals(source))
        {
            return known.Shape;
        }

        var margin = StyleLength.Create(source.Style.Rare.ShapeMargin).ToSingle(source.PercentageBase.ToSingle());
        var shape = CreateNew(source, margin);
        _shapes.AddOrUpdate(source.Box, new KnownShape(source, shape));
        return shape;
    }

    private static Vector2 ToVector(PhysicalSize size)
    {
        return new Vector2(size.Width.ToSingle(), size.Height.ToSingle());
    }

    // Converts places in a box of this size to the coordinates of the lines.
    private static Matrix3x2 CreateMatrix(CssWritingDirection direction, Vector2 size)
    {
        switch (direction.WritingMode)
        {
            case CssValueKeyword.HorizontalTb:
                return Matrix3x2.Identity;
            case CssValueKeyword.VerticalRl:
            case CssValueKeyword.SidewaysRl:
                return new Matrix3x2(0, -1, 1, 0, 0, size.X);
            case CssValueKeyword.VerticalLr:
                return new Matrix3x2(0, 1, 1, 0, 0, 0);
            case CssValueKeyword.SidewaysLr:
                return new Matrix3x2(0, 1, -1, 0, size.Y, 0);
            default:
                throw new ArgumentOutOfRangeException(nameof(direction), direction.WritingMode, "The writing mode is not defined.");
        }
    }

    private static EllipseShape CreateEllipse(CssEllipseValue ellipse, FloatShapeSource source, Vector2 size, Matrix3x2 matrix, float margin)
    {
        var center = BasicShapes.FindCenter(ellipse, size);
        var radii = BasicShapes.FindRadii(ellipse, center, size);
        var lineRadii = source.Direction.IsHorizontal
            ? radii
            : new Vector2(radii.Y, radii.X);
        return new EllipseShape(Vector2.Transform(center, matrix), lineRadii, margin);
    }

    private static PolygonShape CreatePolygon(CssPolygonValue polygon, Vector2 size, Matrix3x2 matrix, float margin)
    {
        var points = new Vector2[polygon.Points.Length];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = Vector2.Transform(BasicShapes.FindPoint((CssPairValue)polygon.Points[i], size), matrix);
        }

        return new PolygonShape(points, margin);
    }

    private static BoxShape CreateBox(RoundedRect shape, FloatShapeSource source, Matrix3x2 matrix, float margin)
    {
        return new BoxShape(shape, shape.Rect.Transform(matrix), source.Direction.WritingMode, margin);
    }

    // The area of the box with its margins, in the coordinates of the lines
    private static PaintRect FindMarginRect(FloatShapeSource source)
    {
        var insets = source.Insets;
        var margins = source.Margins;
        var rect = new PhysicalRect(
            new PhysicalOffset(-insets.Left - margins.Left, -insets.Top - margins.Top),
            new PhysicalSize(
                (source.Size.Width + margins.HorizontalSum).ClampNegativeToZero(),
                (source.Size.Height + margins.VerticalSum).ClampNegativeToZero()));
        return Snap(rect, source);
    }

    private static PaintRect Snap(PhysicalRect rect, FloatShapeSource source)
    {
        var lineRect = source.Direction.ToLogical(rect, source.ReferenceSize);
        return PaintRect.Snap(new PhysicalRect(
            new PhysicalOffset(lineRect.Offset.Inline, lineRect.Offset.Block),
            new PhysicalSize(lineRect.Size.Inline, lineRect.Size.Block)));
    }

    // Finds the first and the last pixel in each row that are less transparent than the threshold.
    private static void AddRows(PixelRows rows, SKBitmap bitmap, int left, int top, byte threshold)
    {
        var pixels = bitmap.GetPixelSpan();
        for (var i = 0; i < bitmap.Height; i++)
        {
            var row = pixels.Slice(i * bitmap.RowBytes, bitmap.Width);
            var start = row.IndexOfAnyExceptInRange((byte)0, threshold);
            if (start >= 0)
            {
                rows.Add(top + i, new PixelInterval(left + start, left + row.LastIndexOfAnyExceptInRange((byte)0, threshold) + 1));
            }
        }
    }

    // Returns null for a picture that has not arrived yet.
    private FloatShape? CreateNew(FloatShapeSource source, float margin)
    {
        var size = ToVector(source.ReferenceSize);
        var matrix = CreateMatrix(source.Direction, size);
        var value = source.Style.Rare.ShapeOutside;
        var shape = value is CssListValue { Values: [var first, _] }
            ? first
            : value;
        switch (shape)
        {
            case CssKeywordValue:
                var border = BorderShapes.GetBorder(source.Style, new PhysicalRect(default, source.ReferenceSize), BoxSides.All);
                return CreateBox(border, source, matrix, margin);
            case CssInsetValue inset:
                return CreateBox(BasicShapes.CreateInset(inset, PaintRect.FromSize(0, 0, size.X, size.Y)), source, matrix, margin);
            case CssEllipseValue ellipse:
                return CreateEllipse(ellipse, source, size, matrix, margin);
            case CssPolygonValue { CornerRadius: null } polygon:
                return CreatePolygon(polygon, size, matrix, margin);
            case CssPolygonValue:
            case CssPathValue:
            case CssShapeValue:
                var path = BasicShapes.Create(shape, PaintRect.FromSize(0, 0, size.X, size.Y), source.Style.EffectiveZoom);
                return CreatePathShape(path.Transform(matrix), source, margin);
            default:
                return CreateImageShape(shape, source, margin);
        }
    }

    private PixelShape CreatePathShape(PaintPath path, FloatShapeSource source, float margin)
    {
        var marginRect = FindMarginRect(source);
        var bounds = path.IsEmpty
            ? default
            : path.FindTightBounds();

        // Everything outside of the reference box at its start is cut off. The place in the bitmap has an influence on the soft edges, so it always starts
        // at the corner of the box, as in Chrome.
        var area = new PaintRect(0, 0, MathF.Ceiling(bounds.Right), float.Min(MathF.Ceiling(bounds.Bottom), marginRect.Bottom));

        // With negative margins, the reference box is larger than the area with the margins.
        var usedRect = new PaintRect(marginRect.Left, float.Min(marginRect.Top, 0), marginRect.Right, float.Max(marginRect.Bottom, 0));
        return CreatePixelShape(source, usedRect, area, 0, margin, canvas =>
        {
            var list = new DisplayListBuilder(_limits);
            list.DrawPath(path, PaintColor.Black);
            SkiaPainter.Draw(canvas, list.Build());
        });
    }

    private PixelShape? CreateImageShape(CssValue value, FloatShapeSource source, float margin)
    {
        var style = source.Style;
        if (StyleImage.Find(value, style, source.Box.Tree.Images) is not { } image)
        {
            return null;
        }

        var imageRect = Snap(FindImageRect(image, source), source);
        var marginRect = FindMarginRect(source);
        var size = source.Direction.IsHorizontal
            ? imageRect.Size
            : new Vector2(imageRect.Height, imageRect.Width);

        // The picture only counts inside of the reference box, except beside it.
        var boxHeight = source.Direction.ToLogical(source.ReferenceSize).Block.ToFloor();
        var area = imageRect.Intersect(new PaintRect(
            imageRect.Left,
            float.Max(marginRect.Top, 0),
            imageRect.Right,
            float.Min(marginRect.Bottom, boxHeight)));
        var threshold = (byte)(style.Rare.ShapeImageThreshold * byte.MaxValue);
        return CreatePixelShape(source, marginRect, area, threshold, margin, canvas =>
        {
            var list = new DisplayListBuilder(_limits);
            list.Transform(CreateMatrix(source.Direction, size) * Matrix3x2.CreateTranslation(imageRect.TopLeft));
            var destination = PaintRect.FromSize(0, 0, size.X, size.Y);
            if (image.File is null)
            {
                list.Fill(destination, image.CreateFill(style, size), Vector2.Zero);
            }
            else if (image.File.GetImage(size, style.EffectiveZoom, style.IsDark) is { } picture)
            {
                var isPixelated = style.HasSharpPixels;
                list.Add(new ImageStep(picture, PaintRect.FromSize(0, 0, picture.Width, picture.Height), destination, isPixelated));
            }

            SkiaPainter.Draw(canvas, list.Build());
        });
    }

    // The place of the picture relative to the reference box
    private static PhysicalRect FindImageRect(StyleImage image, FloatShapeSource source)
    {
        var insets = source.Borders + source.Padding;
        if (source.Box is LayoutReplaced { Content: { Image: ImageFile } content })
        {
            // The shape is that of the displayed picture.
            return ImagePainter.FindImageRect(source.Style, new PhysicalRect(default, source.Size).Shrink(insets), content);
        }

        var size = image.NaturalSize.FindSize(ToVector(source.ReferenceSize));
        return new PhysicalRect(default, new PhysicalSize(LayoutUnit.Round(size.X), LayoutUnit.Round(size.Y)));
    }

    // Draws an area with one byte for each pixel. The coordinates are those of the lines, and the rows of the area are inside of the margins.
    private PixelShape CreatePixelShape(FloatShapeSource source, PaintRect marginRect, PaintRect area, byte threshold, float margin, Action<SKCanvas> draw)
    {
        var rows = new PixelRows((int)marginRect.Top, (int)marginRect.Height);
        if (area.IsEmpty || (double)area.Width * area.Height > _limits.MaximumPixelCount)
        {
            return new PixelShape(rows);
        }

        using var bitmap = new SKBitmap(new SKImageInfo((int)area.Width, (int)area.Height, SKColorType.Alpha8, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.Transparent);
            canvas.Translate(-area.Left, -area.Top);
            draw(canvas);
        }

        AddRows(rows, bitmap, (int)area.Left, (int)area.Top, threshold);
        if (margin > 0)
        {
            var largestMargin = float.Max(marginRect.Width, marginRect.Height) * MathF.Sqrt(2);
            rows = rows.Expand((int)float.Min(MathF.Ceiling(margin), largestMargin), source.Box.Tree.CancellationToken);
        }

        return new PixelShape(rows);
    }

    private sealed class KnownShape
    {
        public FloatShapeSource Source { get; }

        public FloatShape? Shape { get; }

        public KnownShape(FloatShapeSource source, FloatShape? shape)
        {
            Source = source;
            Shape = shape;
        }
    }
}
