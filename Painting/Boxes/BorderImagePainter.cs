// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Css;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Painting.Backgrounds;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;
using HyperText.Style;

namespace HyperText.Painting.Boxes;

// Draws an image in the place of a border. The corners of the image become the corners of the box, and the sides become longer or repeat.
internal sealed class BorderImagePainter
{
    private readonly DisplayListBuilder _list;
    private readonly PaintImage? _picture;
    private readonly PaintFill? _fill;
    private readonly bool _isPixelated;

    // The image consists either of a picture, or of colors from the style.
    private BorderImagePainter(DisplayListBuilder list, PaintImage? picture, PaintFill? fill, bool isPixelated)
    {
        _list = list;
        _picture = picture;
        _fill = fill;
        _isPixelated = isPixelated;
    }

    // If a side is missing, the middle of the image starts at the edge of the box.
    public static void Draw(DisplayListBuilder list, ComputedStyle style, BorderImage image, BackgroundArea area, BoxSides sides = BoxSides.All)
    {
        if (area.Kind is not BackgroundAreaKind.LinePart)
        {
            Draw(list, style, image, area.PaintRect, sides);
            return;
        }

        // The image belongs to a single long line, and each part of the element displays a piece of it.
        list.Save();
        list.Clip(PaintRect.Snap(FindVisibleRect(area, image.FindOutsets(style))));
        Draw(list, style, image, area.PositioningRect, sides);
        list.Restore();
    }

    private static void Draw(DisplayListBuilder list, ComputedStyle style, BorderImage image, PhysicalRect rect, BoxSides sides)
    {
        var exactArea = rect.Expand(image.FindOutsets(style));
        var area = PaintRect.Snap(exactArea);
        var naturalSize = image.Image.NaturalSize;
        var size = naturalSize.FindSize(new Vector2(exactArea.Size.Width.ToSingle(), exactArea.Size.Height.ToSingle()));
        if (area.IsEmpty || size.X <= 0 || size.Y <= 0)
        {
            return;
        }

        var picture = image.Image.File?.GetImage(size, style.EffectiveZoom, style.IsDark);
        if (picture is null && image.Image.File is not null)
        {
            return;
        }

        var fill = picture is null
            ? image.Image.CreateFill(style, size)
            : null;
        var imageSize = picture is null
            ? size
            : new Vector2(picture.Width, picture.Height);
        var painter = new BorderImagePainter(list, picture, fill, style.HasSharpPixels);
        var grid = new BorderImageGrid(image, imageSize, imageSize * style.EffectiveZoom / size, style, area, sides);
        foreach (var piece in grid.CreatePieces())
        {
            painter.Draw(piece);
        }
    }

    // The part of an element in one line, with the image outside of the edges that are in this line
    private static PhysicalRect FindVisibleRect(BackgroundArea area, PhysicalStrut outsets)
    {
        return area.PaintRect.Expand(new PhysicalStrut(
            Select(outsets.Top, BoxSides.Top),
            Select(outsets.Right, BoxSides.Right),
            Select(outsets.Bottom, BoxSides.Bottom),
            Select(outsets.Left, BoxSides.Left)));

        LayoutUnit Select(LayoutUnit outset, BoxSides side)
        {
            return area.Sides.HasFlag(side)
                ? outset
                : LayoutUnit.Zero;
        }
    }

    private void Draw(BorderImagePiece piece)
    {
        if (_fill is SolidFill { Color: var color })
        {
            _list.Fill(piece.Destination, color);
            return;
        }

        if (piece.IsRepeated)
        {
            DrawTiles(piece);
            return;
        }

        if (_picture is not null)
        {
            _list.Add(new ImageStep(_picture, piece.Source, piece.Destination, _isPixelated, true));
            return;
        }

        var scale = piece.Destination.Size / piece.Source.Size;
        var matrix = Matrix3x2.CreateScale(scale) * Matrix3x2.CreateTranslation(piece.Destination.TopLeft - (piece.Source.TopLeft * scale));
        _list.Fill(piece.Destination, new TransformedFill(_fill!, matrix), default);
    }

    private void DrawTiles(BorderImagePiece piece)
    {
        var source = piece.Source;
        var destination = piece.Destination;
        if (FindRepetition(piece.RepeatX, destination.Width, source.Width * piece.Scale.X) is not { } horizontal
            || FindRepetition(piece.RepeatY, destination.Height, source.Height * piece.Scale.Y) is not { } vertical)
        {
            return;
        }

        // Only whole pixels of a picture can repeat.
        var scale = piece.Scale * new Vector2(horizontal.Scale, vertical.Scale);
        var usedSource = _picture is BitmapImage
            ? source.RoundUp().Intersect(new PaintRect(0, 0, _picture.Width, _picture.Height))
            : source;
        var start = destination.TopLeft + new Vector2(horizontal.Start, vertical.Start) + ((usedSource.TopLeft - source.TopLeft) * scale);
        var size = usedSource.Size * scale;
        var tile = PaintRect.FromSize(start.X, start.Y, size.X, size.Y);
        var distance = size + new Vector2(horizontal.Space, vertical.Space);
        if (!tile.IsEmpty)
        {
            _list.Fill(destination, new PatternFill(_picture, _fill as GradientFill, tile, distance, _isPixelated, usedSource), default);
        }
    }

    // Returns null if not even one of the tiles fits, and nothing is visible.
    private static Repetition? FindRepetition(CssValueKeyword repeat, float areaLength, float tileLength)
    {
        switch (repeat)
        {
            case CssValueKeyword.Round:
                var count = float.Max(1, MathF.Round(areaLength / tileLength, MidpointRounding.AwayFromZero));
                return new Repetition(areaLength / (tileLength * count), 0, 0);
            case CssValueKeyword.Repeat:
                // One of the tiles is in the middle.
                return new Repetition(1, (areaLength - tileLength) / 2, 0);
            case CssValueKeyword.Space:
                var wholeCount = MathF.Floor(areaLength / tileLength);
                var space = (areaLength - (tileLength * wholeCount)) / (wholeCount + 1);
                return wholeCount > 0
                    ? new Repetition(1, space, space)
                    : null;
            case CssValueKeyword.Stretch:
                return new Repetition(1, 0, 0);
            default:
                throw new ArgumentOutOfRangeException(nameof(repeat), repeat, "The repetition is not defined.");
        }
    }

    // The place of the tiles in one direction
    private readonly struct Repetition
    {
        public float Scale { get; }

        // The place of the first tile
        public float Start { get; }

        // The gap between two tiles
        public float Space { get; }

        public Repetition(float scale, float start, float space)
        {
            Scale = scale;
            Start = start;
            Space = space;
        }
    }
}
