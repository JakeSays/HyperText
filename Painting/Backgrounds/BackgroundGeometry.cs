// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Css;
using HyperText.Layout.Backgrounds;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;

namespace HyperText.Painting.Backgrounds;

// Finds the size, the place and the repetition of a background image. Most sizes exist in two
// forms: the exact one of the layout, and one on whole pixels. The second one lets the images meet
// the borders exactly.
internal sealed class BackgroundGeometry
{
    private PhysicalRect _exactArea;
    private PhysicalSize _tileSize;
    private PhysicalSize _spacing;

    // The start of the filled area in the first tile
    private PhysicalOffset _phase;

    // The filled area on whole pixels
    public PhysicalRect SnappedArea { get; private set; }

    // The exact size at the place on whole pixels
    public PhysicalRect ExactArea => new(SnappedArea.Offset, _exactArea.Size);

    public PhysicalSize TileSize => _tileSize;

    public PhysicalSize Spacing => _spacing;

    // The place of the tile that contains the start of the area
    public PhysicalRect FirstTile => new(
        SnappedArea.Offset - new PhysicalOffset(
            FindRemainder(_phase.Left, _tileSize.Width + _spacing.Width),
            FindRemainder(_phase.Top, _tileSize.Height + _spacing.Height)),
        _tileSize);

    private BackgroundGeometry()
    {
    }

    // The natural size is in pixels of the screen. The window is the area of a fixed image, or null
    // if the image is not fixed. The hidden sides are those with a border that nothing shines
    // through.
    public static BackgroundGeometry Create(
        BackgroundLayer layer,
        BackgroundArea area,
        ReplacedContent naturalSize,
        PhysicalRect? window,
        BoxSides hiddenSides)
    {
        var geometry = new BackgroundGeometry();
        geometry.Calculate(layer, area, naturalSize, window, hiddenSides);
        return geometry;
    }

    private void Calculate(BackgroundLayer layer, BackgroundArea area, ReplacedContent naturalSize, PhysicalRect? window, BoxSides hiddenSides)
    {
        PhysicalRect exactPositioning;
        PhysicalRect snappedPositioning;
        if (window is { } visibleArea)
        {
            exactPositioning = visibleArea;
            snappedPositioning = exactPositioning;
            _exactArea = area.PaintRect;
            SnappedArea = ToPhysical(PaintRect.Snap(area.PaintRect));
        }
        else
        {
            _exactArea = ShrinkToBox(area.PaintRect, layer.Clip, area, out var snappedArea);
            SnappedArea = snappedArea;
            if (layer.Clip is CssValueKeyword.BorderBox && area.Kind is BackgroundAreaKind.Box)
            {
                // The image ends at the border, or else its last pixels would mix with the first
                // ones of the next tile.
                var hiddenBorders = SelectSides(area.Borders, hiddenSides);
                _exactArea = _exactArea.Shrink(hiddenBorders);
                SnappedArea = SnappedArea.Shrink(TruncateBorders(hiddenBorders));
            }

            exactPositioning = ShrinkToBox(area.PositioningRect, layer.Origin, area, out snappedPositioning);
        }

        FindTileSize(layer, naturalSize, exactPositioning.Size, snappedPositioning.Size);
        var exactOffset = exactPositioning.Offset - _exactArea.Offset;
        var snappedOffset = snappedPositioning.Offset - SnappedArea.Offset;
        PlaceHorizontally(layer, exactPositioning.Size, snappedPositioning.Size, exactOffset.Left, snappedOffset.Left);
        PlaceVertically(layer, exactPositioning.Size, snappedPositioning.Size, exactOffset.Top, snappedOffset.Top);
        _exactArea = Intersect(_exactArea, area.PaintRect);
        SnappedArea = ToPhysical(PaintRect.Snap(Intersect(SnappedArea, area.PaintRect)));
    }

    // Finds the content box, the padding box or the border box.
    private static PhysicalRect ShrinkToBox(PhysicalRect rect, CssValueKeyword box, BackgroundArea area, out PhysicalRect snappedRect)
    {
        var borders = area.Borders;
        switch (box)
        {
            case CssValueKeyword.ContentBox or CssValueKeyword.FillBox when !area.Padding.IsZero:
                var contentRect = rect.Shrink(borders + area.Padding);
                snappedRect = ToPhysical(PaintRect.Snap(contentRect));
                return contentRect;
            case CssValueKeyword.ContentBox:
            case CssValueKeyword.FillBox:
            case CssValueKeyword.PaddingBox:
                var paddingRect = rect.Shrink(borders);
                snappedRect = area.Kind is BackgroundAreaKind.Box
                    ? ToPhysical(PaintRect.Snap(rect)).Shrink(TruncateBorders(borders))
                    : ToPhysical(PaintRect.Snap(paddingRect));
                return paddingRect;
            case CssValueKeyword.BorderBox:
            case CssValueKeyword.StrokeBox:
            case CssValueKeyword.ViewBox:
            case CssValueKeyword.NoClip:
            case CssValueKeyword.Text:
            case CssValueKeyword.BorderArea:
                snappedRect = ToPhysical(PaintRect.Snap(rect));
                return rect;
            default:
                throw new ArgumentOutOfRangeException(nameof(box), box, "The box is not defined.");
        }
    }

    private void FindTileSize(BackgroundLayer layer, ReplacedContent naturalSize, PhysicalSize exactSize, PhysicalSize snappedSize)
    {
        if (layer.SizeKeyword is { } keyword)
        {
            FitTile(keyword is CssValueKeyword.Cover, naturalSize, snappedSize);
            return;
        }

        // An image that lacks a size of its own fills the box on whole pixels.
        var areaSize = naturalSize.IsUndefined
            ? snappedSize
            : exactSize;
        if (layer.Width.IsAuto && layer.Height.IsAuto)
        {
            var size = naturalSize.FindSize(new Vector2(areaSize.Width.ToSingle(), areaSize.Height.ToSingle()));
            _tileSize = new PhysicalSize(LayoutUnit.Floor(size.X).ClampNegativeToZero(), LayoutUnit.Floor(size.Y).ClampNegativeToZero());
            return;
        }

        var ratio = naturalSize.FindRatio() is { IsEmpty: false } naturalRatio
            ? naturalRatio
            : default(PhysicalSize?);
        LayoutUnit width;
        LayoutUnit height;
        if (layer.Width.IsAuto)
        {
            height = layer.Height.ToLayoutUnit(areaSize.Height);
            width = ratio is { } widthRatio
                ? FitToRatio(height, widthRatio.Width, widthRatio.Height)
                : FindNaturalLength(naturalSize.Width, areaSize.Width);
        }
        else
        {
            width = layer.Width.ToLayoutUnit(areaSize.Width);
            if (!layer.Height.IsAuto)
            {
                height = layer.Height.ToLayoutUnit(areaSize.Height);
            }
            else
            {
                height = ratio is { } heightRatio
                    ? FitToRatio(width, heightRatio.Height, heightRatio.Width)
                    : FindNaturalLength(naturalSize.Height, areaSize.Height);
            }
        }

        _tileSize = new PhysicalSize(width.ClampNegativeToZero(), height.ClampNegativeToZero());
    }

    private static LayoutUnit FindNaturalLength(float? naturalLength, LayoutUnit areaLength)
    {
        return naturalLength is { } length
            ? LayoutUnit.Floor(length)
            : areaLength;
    }

    private void FitTile(bool isCover, ReplacedContent naturalSize, PhysicalSize size)
    {
        _tileSize = size;
        if (naturalSize.FindRatio() is not { IsEmpty: false } ratio)
        {
            return;
        }

        var ratioWidth = ratio.Width;
        var ratioHeight = ratio.Height;

        var heightForWidth = size.Width.Scale(ratioHeight, ratioWidth);
        var usesWidth = isCover
            ? heightForWidth >= size.Height
            : heightForWidth <= size.Height;
        var width = usesWidth
            ? size.Width
            : size.Height.Scale(ratioWidth, ratioHeight);
        var height = usesWidth
            ? heightForWidth
            : size.Height;
        _tileSize = new PhysicalSize(RoundOther(width, size.Width), RoundOther(height, size.Height));

        // The size that does not fill the box is a whole number, so that the edge of the image is
        // sharp.
        LayoutUnit RoundOther(LayoutUnit length, LayoutUnit boxLength)
        {
            var one = LayoutUnit.FromPixels(1);
            if (length == boxLength)
            {
                return length;
            }

            var usedLength = isCover
                ? length
                : LayoutUnit.FromPixels(length.ToNearestInteger());
            return LayoutUnit.Max(one, usedLength);
        }
    }

    private void PlaceHorizontally(BackgroundLayer layer, PhysicalSize exactSize, PhysicalSize snappedSize, LayoutUnit exactOffset, LayoutUnit snappedOffset)
    {
        var repeat = layer.RepeatX;
        if (repeat is CssValueKeyword.Round && snappedSize.Width > LayoutUnit.Zero && _tileSize.Width > LayoutUnit.Zero)
        {
            var width = RoundTileSize(snappedSize.Width, _tileSize.Width);
            if (layer.Height.IsAuto && layer.RepeatY is not CssValueKeyword.Round)
            {
                _tileSize.Height = FitToRatio(width, _tileSize.Height, _tileSize.Width);
            }

            _tileSize.Width = width;
        }

        var exactPosition = exactOffset + layer.PositionX.ToLayoutUnit(exactSize.Width - _tileSize.Width);
        var snappedPosition = snappedOffset + layer.PositionX.ToLayoutUnit(snappedSize.Width - _tileSize.Width);
        if (repeat is CssValueKeyword.Space && _tileSize.Width > LayoutUnit.Zero)
        {
            if (FindSpacing(snappedSize.Width, _tileSize.Width) is { } spacing)
            {
                _spacing.Width = spacing;
                _phase.Left = -snappedOffset;
                return;
            }

            repeat = CssValueKeyword.NoRepeat;
        }

        if (repeat is not CssValueKeyword.NoRepeat)
        {
            var usedPosition = repeat is CssValueKeyword.Round
                ? snappedPosition
                : exactPosition;
            _phase.Left = -usedPosition;
            return;
        }

        if (layer.FillsArea)
        {
            _phase.Left = -exactPosition;
            _spacing.Width = _exactArea.Size.Width;
            return;
        }

        var area = SnappedArea;
        if (exactPosition > LayoutUnit.Zero)
        {
            // The area only starts where the image is.
            _exactArea.Offset = new PhysicalOffset(_exactArea.Left + exactPosition, _exactArea.Top);
            _exactArea.Size = new PhysicalSize(_tileSize.Width, _exactArea.Size.Height);
            area.Offset = new PhysicalOffset(LayoutUnit.FromPixels(_exactArea.Left.ToNearestInteger()), area.Top);
            area.Size = new PhysicalSize(_tileSize.Width, area.Size.Height);
        }
        else
        {
            _phase.Left = -exactPosition;
            _exactArea.Size = new PhysicalSize(_tileSize.Width + exactPosition, _exactArea.Size.Height);
            area.Size = new PhysicalSize(_tileSize.Width + snappedPosition, area.Size.Height);
        }

        SnappedArea = area;
    }

    private void PlaceVertically(BackgroundLayer layer, PhysicalSize exactSize, PhysicalSize snappedSize, LayoutUnit exactOffset, LayoutUnit snappedOffset)
    {
        var repeat = layer.RepeatY;
        if (repeat is CssValueKeyword.Round && snappedSize.Height > LayoutUnit.Zero && _tileSize.Height > LayoutUnit.Zero)
        {
            var height = RoundTileSize(snappedSize.Height, _tileSize.Height);
            if (layer.Width.IsAuto && layer.RepeatX is not CssValueKeyword.Round)
            {
                _tileSize.Width = FitToRatio(height, _tileSize.Width, _tileSize.Height);
            }

            _tileSize.Height = height;
        }

        var exactPosition = exactOffset + layer.PositionY.ToLayoutUnit(exactSize.Height - _tileSize.Height);
        var snappedPosition = snappedOffset + layer.PositionY.ToLayoutUnit(snappedSize.Height - _tileSize.Height);
        if (repeat is CssValueKeyword.Space && _tileSize.Height > LayoutUnit.Zero)
        {
            if (FindSpacing(snappedSize.Height, _tileSize.Height) is { } spacing)
            {
                _spacing.Height = spacing;
                _phase.Top = -snappedOffset;
                return;
            }

            repeat = CssValueKeyword.NoRepeat;
        }

        if (repeat is not CssValueKeyword.NoRepeat)
        {
            var usedPosition = repeat is CssValueKeyword.Round
                ? snappedPosition
                : exactPosition;
            _phase.Top = -usedPosition;
            return;
        }

        if (layer.FillsArea)
        {
            _phase.Top = -exactPosition;
            _spacing.Height = _exactArea.Size.Height;
            return;
        }

        var area = SnappedArea;
        if (exactPosition > LayoutUnit.Zero)
        {
            _exactArea.Offset = new PhysicalOffset(_exactArea.Left, _exactArea.Top + exactPosition);
            _exactArea.Size = new PhysicalSize(_exactArea.Size.Width, _tileSize.Height);
            area.Offset = new PhysicalOffset(area.Left, LayoutUnit.FromPixels(_exactArea.Top.ToNearestInteger()));
            area.Size = new PhysicalSize(area.Size.Width, _tileSize.Height);
        }
        else
        {
            _phase.Top = -exactPosition;
            _exactArea.Size = new PhysicalSize(_exactArea.Size.Width, _tileSize.Height + exactPosition);
            area.Size = new PhysicalSize(area.Size.Width, _tileSize.Height + snappedPosition);
        }

        SnappedArea = area;
    }

    // The size closest to the usual one with which a whole number of tiles fills the box
    private static LayoutUnit RoundTileSize(LayoutUnit boxSize, LayoutUnit tileSize)
    {
        var count = Math.Max(1, (boxSize / tileSize).ToNearestInteger());
        return boxSize / count;
    }

    // Returns null if two tiles do not fit beside each other.
    private static LayoutUnit? FindSpacing(LayoutUnit boxSize, LayoutUnit tileSize)
    {
        var count = (boxSize / tileSize).ToInteger();
        return count > 1
            ? (boxSize - (tileSize * count)) / (count - 1)
            : null;
    }

    private static LayoutUnit FitToRatio(LayoutUnit size, LayoutUnit ratioSize, LayoutUnit ratioOther)
    {
        var result = size.Scale(ratioSize, ratioOther);

        // An image never disappears completely.
        return size >= LayoutUnit.FromPixels(1)
            ? LayoutUnit.Max(result, LayoutUnit.FromPixels(1))
            : result;
    }

    private static LayoutUnit FindRemainder(LayoutUnit value, LayoutUnit divisor)
    {
        if (divisor <= LayoutUnit.Zero)
        {
            return LayoutUnit.Zero;
        }

        var remainder = value.RawValue % divisor.RawValue;
        if (remainder < 0)
        {
            remainder += divisor.RawValue;
        }

        return LayoutUnit.FromRawValue(remainder);
    }

    private static PhysicalStrut SelectSides(PhysicalStrut borders, BoxSides sides)
    {
        return new PhysicalStrut(
            SelectSide(borders.Top, sides.HasFlag(BoxSides.Top)),
            SelectSide(borders.Right, sides.HasFlag(BoxSides.Right)),
            SelectSide(borders.Bottom, sides.HasFlag(BoxSides.Bottom)),
            SelectSide(borders.Left, sides.HasFlag(BoxSides.Left)));
    }

    private static LayoutUnit SelectSide(LayoutUnit border, bool isSelected)
    {
        return isSelected
            ? border
            : LayoutUnit.Zero;
    }

    private static PhysicalStrut TruncateBorders(PhysicalStrut borders)
    {
        return new PhysicalStrut(
            LayoutUnit.FromPixels(borders.Top.ToInteger()),
            LayoutUnit.FromPixels(borders.Right.ToInteger()),
            LayoutUnit.FromPixels(borders.Bottom.ToInteger()),
            LayoutUnit.FromPixels(borders.Left.ToInteger()));
    }

    private static PhysicalRect ToPhysical(PaintRect rect)
    {
        var offset = new PhysicalOffset(LayoutUnit.FromPixels(rect.Left), LayoutUnit.FromPixels(rect.Top));
        return new PhysicalRect(offset, new PhysicalSize(LayoutUnit.FromPixels(rect.Width), LayoutUnit.FromPixels(rect.Height)));
    }

    private static PhysicalRect Intersect(PhysicalRect first, PhysicalRect second)
    {
        var left = LayoutUnit.Max(first.Left, second.Left);
        var top = LayoutUnit.Max(first.Top, second.Top);
        var right = LayoutUnit.Min(first.Right, second.Right);
        var bottom = LayoutUnit.Min(first.Bottom, second.Bottom);
        var size = new PhysicalSize((right - left).ClampNegativeToZero(), (bottom - top).ClampNegativeToZero());
        return new PhysicalRect(new PhysicalOffset(left, top), size);
    }
}
