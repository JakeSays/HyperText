// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Backgrounds;
using HyperText.Layout.Borders;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Painting.Boxes;
using HyperText.Painting.Display;
using HyperText.Painting.Pages;
using HyperText.Painting.Skia;
using HyperText.Painting.Svg;
using HyperText.Style;

namespace HyperText.Painting.Backgrounds;

// Draws the color and the images of a background.
internal sealed class BackgroundPainter
{
    private readonly DisplayListBuilder _list;
    private readonly ImageProvider _images;
    private readonly PaperColors _paper;

    // The visible part of the page
    private readonly PhysicalRect _window;

    // Whether a transformation applies to the current box. Its images move with it then, even if
    // their style attaches them to the window.
    public bool IsTransformed { get; set; }

    // Whether an image so far stays at its place in the window when the user scrolls.
    public bool HasFixedImages { get; private set; }

    public BackgroundPainter(DisplayListBuilder list, SvgPaintScene scene, PhysicalRect window)
    {
        _list = list;
        _images = scene.Images;
        _paper = scene.Paper;
        _window = window;
    }

    // The style of the box can differ from the one with the background, because cells draw the
    // background of their row. The action draws the text of the box, for a background that is only
    // visible inside of the letters.
    public void Draw(
        ComputedStyle style,
        ComputedStyle boxStyle,
        BackgroundArea area,
        BleedAvoidance bleedAvoidance = BleedAvoidance.None,
        Action? drawText = null)
    {
        if (area.PaintRect.IsEmpty || !BackgroundImages.HasBackground(style))
        {
            return;
        }

        if (!IsNone(boxStyle.Border.BorderImageSource) || boxStyle.List.BorderCollapse is CssValueKeyword.Collapse)
        {
            area = area.SeparateFromBorder();
        }

        var layers = BackgroundLayer.Create(style.Background);
        var color = PaintColor.Create(style.Resolve(style.Background.BackgroundColor));
        var hasBlending = layers.Exists(static layer => layer.BlendMode is not PaintBlendMode.Normal && !IsNone(layer.Image));
        var isHidden = _paper.HidesBackground(boxStyle);
        if (hasBlending)
        {
            _list.BeginLayer(1);
        }

        for (var i = layers.Count - 1; i >= 0; i--)
        {
            var isLast = i == layers.Count - 1;
            var layerColor = isLast
                ? color
                : default;
            if (!isHidden)
            {
                DrawLayer(style, boxStyle, area, layers[i], FindImage(style, layers[i]), layerColor, bleedAvoidance, drawText);
            }
            else if (!layerColor.IsTransparent || !IsNone(layers[i].Image))
            {
                // White still covers what is below the box, just like the background would.
                DrawLayer(style, boxStyle, area, layers[i], null, PaintColor.White, bleedAvoidance, drawText);
            }
        }

        if (hasBlending)
        {
            _list.Restore();
        }
    }

    // Draws an image of a mask, which is similar to that of a background.
    public void DrawMask(ComputedStyle style, BackgroundArea area, BackgroundLayer layer)
    {
        if (!area.PaintRect.IsEmpty)
        {
            DrawLayer(style, style, area.SeparateFromBorder(), layer, FindImage(style, layer), default, BleedAvoidance.None, null);
        }
    }

    private StyleImage? FindImage(ComputedStyle style, BackgroundLayer layer)
    {
        return StyleImage.Find(layer.Image, style, _images);
    }

    private static bool IsNone(CssValue image)
    {
        return image is CssKeywordValue;
    }

    private void DrawLayer(
        ComputedStyle style,
        ComputedStyle boxStyle,
        BackgroundArea area,
        BackgroundLayer layer,
        StyleImage? image,
        PaintColor color,
        BleedAvoidance bleedAvoidance,
        Action? drawText)
    {
        if (image is null && color.IsTransparent)
        {
            return;
        }

        var isScrolled = layer.IsLocal && area.ScrolledContent is not null;
        if (isScrolled)
        {
            _list.Save();
            _list.Clip(area.ScrollClip);
            area = new BackgroundArea(area.ScrolledContent!.Value, area.Borders, area.Padding);
        }

        DrawLayerContent(style, boxStyle, area, layer, image, color, bleedAvoidance, drawText, isScrolled);
        if (isScrolled)
        {
            _list.Restore();
        }
    }

    // The form of the border does not matter for a background that moves with the content of its
    // box.
    private void DrawLayerContent(
        ComputedStyle style,
        ComputedStyle boxStyle,
        BackgroundArea area,
        BackgroundLayer layer,
        StyleImage? image,
        PaintColor color,
        BleedAvoidance bleedAvoidance,
        Action? drawText,
        bool isScrolled)
    {
        var usedClip = area.Kind is BackgroundAreaKind.Document or BackgroundAreaKind.Paper
            ? CssValueKeyword.BorderBox
            : layer.Clip;

        // The corners of the whole box can be cut already.
        var isCut = usedClip is CssValueKeyword.BorderBox && bleedAvoidance is BleedAvoidance.ClipOnly or BleedAvoidance.ClipLayer;
        var isRounded = area.Kind is not BackgroundAreaKind.Paper
            && usedClip is not CssValueKeyword.NoClip
            && !isCut
            && !isScrolled
            && BorderShapes.HasRadius(boxStyle);
        var isBorderArea = usedClip is CssValueKeyword.BorderArea;
        var borderPath = isScrolled || area.Kind is BackgroundAreaKind.Document or BackgroundAreaKind.Paper
            ? null
            : BorderPathPainter.Find(boxStyle, area.PaintRect);
        var shape = borderPath is null
            ? FindShape(boxStyle, area, usedClip, isRounded, bleedAvoidance)
            : FindShape(borderPath, area, isBorderArea);
        var imageArea = borderPath is null
            ? area
            : area.SeparateFromBorder().WithPaintRect(shape.Rect.ToPhysicalRect());
        if (image is null && !isBorderArea && usedClip is not CssValueKeyword.Text && shape.Path is null)
        {
            _list.Fill(shape, color);
            return;
        }

        // A border that lacks gaps only needs the area between its two edges.
        var hasGaps = borderPath is not null || Array.Exists(BorderEdge.Create(boxStyle, area.Sides), static edge => edge.HasGaps);
        var isMasked = usedClip is CssValueKeyword.Text || (isBorderArea && (layer.IncludesText || hasGaps));
        var blendMode = image is null
            ? PaintBlendMode.Normal
            : layer.BlendMode;
        if (isMasked)
        {
            // Only the masked part of the image mixes with the layers below.
            _list.BeginLayer(1, blendMode);
            blendMode = PaintBlendMode.Normal;
        }

        _list.Save();
        if (shape.IsRounded || usedClip is CssValueKeyword.PaddingBox or CssValueKeyword.ContentBox or CssValueKeyword.FillBox)
        {
            _list.Clip(shape);
        }

        if (isBorderArea && !isMasked)
        {
            _list.Clip(BorderShapes.GetBorder(boxStyle, area.PaintRect, area.Sides));
            _list.ClipOut(BorderShapes.GetInnerBorder(boxStyle, area.PaintRect, area.Sides));
        }

        _list.Fill(shape.Rect, color);
        if (image is not null)
        {
            DrawImage(style, imageArea, layer, image, blendMode);
        }

        _list.Restore();
        if (isMasked)
        {
            _list.BeginLayer(1, PaintBlendMode.Mask);
            if (isBorderArea)
            {
                BorderPainter.DrawMask(_list, boxStyle, area.PaintRect, area.Sides, bleedAvoidance);
            }

            if (!isBorderArea || layer.IncludesText)
            {
                drawText?.Invoke();
            }

            _list.Restore();
            _list.Restore();
        }
    }

    // The background is only visible inside of a border with a form of its own, but never outside
    // of the box. If it belongs to the border, it can also be outside, because the lines of the
    // border can be there.
    private static RoundedRect FindShape(BorderPathPainter border, BackgroundArea area, bool isBorderArea)
    {
        var rect = PaintRect.Snap(area.PaintRect);
        return isBorderArea
            ? new RoundedRect(rect.Unite(border.Outer.Rect.RoundUp()))
            : new RoundedRect(rect, border.Background.CreatePath());
    }

    // The visible shape of the background
    private static RoundedRect FindShape(
        ComputedStyle style,
        BackgroundArea area,
        CssValueKeyword clip,
        bool isRounded,
        BleedAvoidance bleedAvoidance)
    {
        var outerWidths = bleedAvoidance is BleedAvoidance.ShrinkBackground
            ? FindSafeWidths(style, area.Sides)
            : default;
        var widths = clip switch
        {
            CssValueKeyword.ContentBox or CssValueKeyword.FillBox => ToWidths(area.Borders + area.Padding),
            CssValueKeyword.PaddingBox => ToWidths(area.Borders),
            CssValueKeyword.BorderBox or CssValueKeyword.Text or CssValueKeyword.BorderArea => outerWidths,
            CssValueKeyword.StrokeBox or CssValueKeyword.ViewBox or CssValueKeyword.NoClip => outerWidths,
            _ => throw new ArgumentOutOfRangeException(nameof(clip), clip, "The box is not defined."),
        };
        var rect = PaintRect.Snap(area.PaintRect);
        return isRounded
            ? BorderShapes.GetExpandedBorder(style, area.PaintRect, widths * -1, area.Sides)
            : new RoundedRect(rect.Expand(widths * -1));
    }

    // The background ends in the middle of the border, or below the outer line of a double one.
    private static EdgeWidths FindSafeWidths(ComputedStyle style, BoxSides sides)
    {
        var edges = BorderEdge.Create(style, sides);
        var isDouble = Array.Exists(edges, static edge => edge.LineStyle is CssValueKeyword.Double);
        var part = isDouble
            ? 1f / 6
            : 1f / 2;
        return new EdgeWidths(
            edges[(int)BoxSide.Top].UsedWidth,
            edges[(int)BoxSide.Right].UsedWidth,
            edges[(int)BoxSide.Bottom].UsedWidth,
            edges[(int)BoxSide.Left].UsedWidth) * part;
    }

    private static EdgeWidths ToWidths(PhysicalStrut strut)
    {
        return new EdgeWidths(
            strut.Top.ToNearestInteger(),
            strut.Right.ToNearestInteger(),
            strut.Bottom.ToNearestInteger(),
            strut.Left.ToNearestInteger());
    }

    private void DrawImage(ComputedStyle style, BackgroundArea area, BackgroundLayer layer, StyleImage image, PaintBlendMode blendMode)
    {
        PhysicalRect? window = layer.IsFixed && !IsTransformed
            ? _window
            : null;
        HasFixedImages |= window is not null;
        var geometry = BackgroundGeometry.Create(layer, area, image.NaturalSize, window, FindHiddenSides(style, area.Sides));
        if (geometry.SnappedArea.IsEmpty || geometry.TileSize.IsEmpty)
        {
            return;
        }

        if (blendMode is PaintBlendMode.Normal)
        {
            DrawTiles(style, geometry, image);
            return;
        }

        // The operation only applies to the area of the image.
        _list.Save();
        _list.Clip(PaintRect.FromExactRect(geometry.SnappedArea));
        _list.BeginLayer(1, blendMode);
        DrawTiles(style, geometry, image);
        _list.Restore();
        _list.Restore();
    }

    // The sides whose border hides the background completely
    private static BoxSides FindHiddenSides(ComputedStyle style, BoxSides sides)
    {
        var hiddenSides = BoxSides.None;
        var edges = BorderEdge.Create(style, sides);
        for (var i = 0; i < edges.Length; i++)
        {
            if (edges[i].ObscuresBackground)
            {
                hiddenSides |= (BoxSides)(1 << i);
            }
        }

        return hiddenSides;
    }

    private void DrawTiles(ComputedStyle style, BackgroundGeometry geometry, StyleImage image)
    {
        var destination = PaintRect.FromExactRect(geometry.SnappedArea);
        var tile = geometry.FirstTile;
        var exactArea = geometry.ExactArea;
        var isSingle = tile.Left <= exactArea.Left && tile.Top <= exactArea.Top && tile.Right >= exactArea.Right && tile.Bottom >= exactArea.Bottom;
        var isPixelated = style.HasSharpPixels;
        var tileRect = PaintRect.FromExactRect(tile);
        if (image.File is not { } file)
        {
            var fill = image.CreateFill(style, new Vector2(tileRect.Width, tileRect.Height));
            if (isSingle || fill is not GradientFill gradient)
            {
                _list.Fill(destination, fill, tileRect.TopLeft);
                return;
            }

            var gradientDistance = new Vector2(tileRect.Width + geometry.Spacing.Width.ToSingle(), tileRect.Height + geometry.Spacing.Height.ToSingle());
            _list.Fill(destination, new PatternFill(null, gradient, tileRect, gradientDistance, false), default);
            return;
        }

        if (file.GetImage(tileRect.Size, style.EffectiveZoom, style.IsDark) is not { } picture)
        {
            return;
        }

        if (isSingle)
        {
            var scale = new Vector2(picture.Width / tileRect.Width, picture.Height / tileRect.Height);
            var offset = exactArea.Offset - tile.Offset;
            var source = PaintRect.FromSize(
                offset.Left.ToSingle() * scale.X,
                offset.Top.ToSingle() * scale.Y,
                exactArea.Size.Width.ToSingle() * scale.X,
                exactArea.Size.Height.ToSingle() * scale.Y);
            _list.Add(new ImageStep(picture, SnapSource(source), destination, isPixelated));
            return;
        }

        // A tile that nearly has the size of the area must not start again at its end.
        var width = FindTileLength(tileRect.Width, destination.Width);
        var height = FindTileLength(tileRect.Height, destination.Height);
        var distance = new Vector2(width + geometry.Spacing.Width.ToSingle(), height + geometry.Spacing.Height.ToSingle());
        var usedTile = PaintRect.FromSize(tileRect.Left, tileRect.Top, width, height);
        _list.Fill(destination, new PatternFill(picture, null, usedTile, distance, isPixelated), default);
    }

    private static float FindTileLength(float tileLength, float areaLength)
    {
        const float Tolerance = 0.5f;
        return MathF.Abs(tileLength - areaLength) <= Tolerance
            ? areaLength
            : tileLength;
    }

    // Parts of an image nearly always start at whole pixels, and a small rounding error would let
    // the neighbors shine through.
    private static PaintRect SnapSource(PaintRect source)
    {
        const float Tolerance = 1f / LayoutUnit.PartsPerPixel;
        var rounded = new PaintRect(MathF.Round(source.Left), MathF.Round(source.Top), MathF.Round(source.Right), MathF.Round(source.Bottom));
        var isClose = MathF.Abs(rounded.Left - source.Left) <= Tolerance
            && MathF.Abs(rounded.Top - source.Top) <= Tolerance
            && MathF.Abs(rounded.Right - source.Right) <= Tolerance
            && MathF.Abs(rounded.Bottom - source.Bottom) <= Tolerance;
        return isClose && !rounded.IsEmpty
            ? rounded
            : source;
    }
}
