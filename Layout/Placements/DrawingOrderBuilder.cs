// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Selectors;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;
using HyperText.Layout.Backgrounds;
using HyperText.Layout.Borders;
using HyperText.Layout.Boxes;
using HyperText.Layout.Decorations;
using HyperText.Layout.Forms;
using HyperText.Layout.Formulas;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Images;
using HyperText.Layout.Inline;
using HyperText.Layout.Layers;
using HyperText.Layout.Planes;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Shapes;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Layout.Svg;
using HyperText.Layout.Tables;
using HyperText.Style;
using HyperText.Style.Selectors;
using HyperText.Style.Values;

namespace HyperText.Layout.Placements;

// Creates the list of everything that is visible on a page, in the order of drawing.
internal sealed partial class DrawingOrderBuilder : PageVisitor
{
    private readonly DrawingOrderList _list;
    private readonly PlacementFactory _factory;
    private readonly SvgScene _scene;
    private readonly LayoutLimits _limits;

    // The area that the background of the page fills. It can be larger than the window.
    private readonly PhysicalRect _pageRect;

    protected override long MaximumRuledCellCount => _limits.MaximumRuledCellCount;

    private PlacementSpace Space => _list.Space;

    private PlacementUnits Units => _list.Space.Units;

    private DrawingOrderBuilder(DrawingOrderList list, PlacementFactory factory, SvgScene scene, LayoutLimits limits, PhysicalRect pageRect)
        : base(scene.Tree)
    {
        _list = list;
        _factory = factory;
        _scene = scene;
        _limits = limits;
        _pageRect = pageRect;
    }

    // The fragment is the box of the window. The size is that of the page, which can be larger than
    // the window.
    public static ImmutableArray<DrawingItem> Create(
        SvgScene scene,
        BoxFragment page,
        PlacementFactory factory,
        PlacementSpace space,
        LayoutLimits limits,
        PhysicalSize pageSize)
    {
        var list = new DrawingOrderList(space);
        var builder = new DrawingOrderBuilder(list, factory, scene, limits, new PhysicalRect(default, pageSize));
        builder.VisitDocument(page);
        return list.Build();
    }

    protected override void Save()
    {
        _list.Save();
    }

    protected override void Restore()
    {
        _list.Restore();
    }

    protected override void Clip(PaintRect rect)
    {
        _list.Clip(new ClipShape(Units.ConvertRect(rect)));
    }

    protected override void Clip(BoxClip clip)
    {
        if (clip.Border is { } border)
        {
            var inside = border.FindInside();
            _list.Clip(new ClipShape(Units.ConvertRect(inside.FindTightBounds()), default, ShapePath.Create(inside, Units)));
        }
        else if (clip.Shape.HasRoundCurves)
        {
            _list.Clip(new ClipShape(Units.ConvertRect(clip.Shape.Rect), new BoxCorners(clip.Shape.Radii, Units.Scale)));
        }
        else
        {
            _list.Clip(new ClipShape(Units.ConvertRect(clip.Shape.Rect), default, ShapePath.Create(CornerOutlines.CreatePath(clip.Shape), Units)));
        }

        if (clip.Limit is { } limit)
        {
            Clip(limit);
        }
    }

    protected override void Transform(Matrix4x4 matrix)
    {
        _list.Transform(matrix);
    }

    protected override PlaneRecorder StartSpace(Matrix4x4 matrix)
    {
        return new PlacementPlaneRecorder(_list, matrix, _limits.MaximumPlaneCount);
    }

    protected override void BeginEffects(PaintLayer layer, Element element, ImmutableArray<BackgroundArea> areas)
    {
        var style = layer.Node.Style;
        var bounds = areas[0].PaintRect;
        foreach (var area in areas)
        {
            bounds = bounds.UniteEvenIfEmpty(area.PaintRect);
        }

        var clipPath = style.Effect.ClipPath is CssUrlValue
            ? null
            : new BoxClipPathFinder(style, areas[0]).Find(style.Effect.ClipPath);
        var clipShape = clipPath is null
            ? null
            : ShapePath.Create(clipPath, Units);
        var effects = new GroupEffects(
            StackingRules.HasPictureEffect(layer.Node),
            StackingRules.IsVisibleIfEmpty(style),
            style.Effect.MixBlendMode is not CssValueKeyword.Normal,
            Units.ConvertRect(bounds),
            clipShape);
        _list.Save();
        _list.BeginEffects(PlacementOwner.Create(layer.Node, style), effects);
    }

    protected override void EndEffects()
    {
        _list.Restore();
    }

    protected override void AddPageBackground(ComputedStyle style, BoxFragment page, FragmentLink root)
    {
        if (!BackgroundImages.HasBackground(style))
        {
            return;
        }

        var owner = new PlacementOwner(PageBackground, null, style);
        var bounds = Units.ConvertRect(PaintRect.Snap(_pageRect));
        var box = new BoxPlacement(owner, bounds, Space.Matrix)
        {
            PositioningBounds = Units.ConvertRect(PaintRect.Snap(new PhysicalRect(root.Offset, root.Fragment.Size))),
        };
        _list.Add(DrawingItemKind.PageBackground, box, DrawnParts.Background);
    }

    protected override void AddBox(BoxDecoration decoration)
    {
        var box = FindBox(decoration);
        var style = decoration.Style;
        var isUsualBox = decoration.Block is null && decoration.Box.Node is not (LayoutTable or LayoutFieldset);
        var appearance = isUsualBox
            ? style.Rare.ControlAppearance
            : ControlAppearance.None;
        if (appearance is not ControlAppearance.None && ControlRules.IsDrawnByTheme(style))
        {
            _list.Add(DrawingItemKind.Control, box, FindShadows(style));
            return;
        }

        var hasBorder = appearance is ControlAppearance.None
            ? decoration.HasBorder
            : ControlRules.HasStyledBorder(appearance);
        AddParts(box, FindParts(style, decoration.HasBackground, hasBorder));
        if (appearance is not ControlAppearance.None && ControlRules.HasSymbol(appearance))
        {
            _list.Add(DrawingItemKind.ControlSymbol, box);
        }
    }

    // The background of a section or of a row is only visible in its cells.
    protected override void AddTablePart(BoxFragment part, PhysicalOffset offset)
    {
        var style = part.Style;
        var box = _factory.Find(part, offset, Space);
        var shadows = FindShadows(style);
        AddParts(box, shadows & DrawnParts.OuterShadow);
        if (BackgroundImages.HasBackground(style))
        {
            AddInCells(PlacementOwner.Create(part.Node, style), TableBackgrounds.FindInCells(part, offset));
        }

        AddParts(box, shadows & DrawnParts.InnerShadow);
    }

    protected override void AddColumnBackground(BoxFragment table, PhysicalOffset offset, TableColumnBox column)
    {
        AddInCells(PlacementOwner.Create(column.Column, column.Column.Style), TableBackgrounds.FindInCells(table, offset, column));
    }

    protected override void AddLineBackground(BoxFragment block, LineItem line, BackgroundArea area)
    {
        var element = PlacementOwner.CreateForText(block.Node, line.Style).Element;
        var owner = new PlacementOwner(element, PlacementOwner.FindName(CssPseudoElement.FirstLine), line.Style);
        var rect = PaintRect.Snap(area.PaintRect);
        _list.Add(DrawingItemKind.Box, new BoxPlacement(owner, Units.ConvertRect(rect), Space.Matrix), DrawnParts.Background);
    }

    protected override void AddRule(LayoutNode node, PlacedRule rule)
    {
        AddRule(PlacementOwner.CreateForText(node, node.Style), rule.Rect, rule.LineStyle, rule.Color, PlacementFactory.Convert(rule.Side));
    }

    // The order is that of the painter: the bars, the corner between them, and the corner for
    // changing the size.
    protected override void AddScrollbars(BoxFragment box, PhysicalOffset offset)
    {
        var hasResizer = ScrollCorner.HasResizer(box);
        if (box.Scrollbars is Scrollbars.None && !hasResizer)
        {
            return;
        }

        // The scroll bars of a very small box are larger than the box.
        _list.Save();
        Clip(PaintRect.Snap(new PhysicalRect(offset, box.Size)));
        AddScrollbar(ScrollbarPlaces.Create(box, offset, true));
        AddScrollbar(ScrollbarPlaces.Create(box, offset, false));
        var node = (LayoutBox)box.Node;
        var corner = ScrollCorner.FindPlace(box, offset);
        if (ScrollCorner.IsFree(box) && (ScrollbarRules.HasCustomLook(node) || !ScrollbarRules.IsOverlay(node)))
        {
            AddCorner(node, CssPseudoElement.ScrollbarCorner, DrawingItemKind.ScrollCorner, corner, ScrollbarRules.HasCustomLook(node));
        }

        if (hasResizer)
        {
            AddCorner(node, CssPseudoElement.Resizer, DrawingItemKind.Resizer, corner, true);
        }

        _list.Restore();
    }

    protected override void AddImage(LayoutReplaced image, BoxFragment box, PhysicalRect rect)
    {
        var padding = box.Borders + box.Padding;
        var contentRect = rect.Shrink(padding);
        if (image.Content?.Image is not { } file || contentRect.IsEmpty)
        {
            return;
        }

        var place = PaintRect.Snap(ImagePlaces.Find(image.Style, contentRect, image.Content));
        var endsAtContent = ClipMargin.EndsAtContent(box);
        var visible = PaintRect.Snap(contentRect);
        if (place.IsEmpty || (endsAtContent && place.Intersect(visible).IsEmpty))
        {
            return;
        }

        _list.Save();
        if (endsAtContent && place.Intersect(visible) != place)
        {
            Clip(visible);
        }

        // The corners of the border cut the image too.
        var clip = endsAtContent
            ? BoxClips.FindContentClip(image.Style, rect, padding)
            : BoxClips.FindOverflowClip(box, rect.Offset);
        if (clip is not null)
        {
            Clip(clip);
        }

        var kind = file switch
        {
            IconImage { IsPlaceholder: true } => DrawingItemKind.ImagePlaceholder,
            IconImage => DrawingItemKind.BrokenImage,
            _ => DrawingItemKind.Image,
        };
        _list.Add(kind, _factory.Find(box, rect.Offset, Space));
        _list.Restore();
    }

    protected override void AddDrawing(SvgRootElement element, BoxFragment box, Vector2 origin)
    {
        AddShapes(element, origin);
    }

    protected override void AddFormula(FormulaParts formula, BoxFragment box, PhysicalOffset offset)
    {
        var owner = PlacementOwner.CreateForText(box.Node, box.Style);
        if (formula.Symbol is { } symbol)
        {
            var origin = offset + formula.SymbolOrigin;
            var source = new TextSource(symbol, new Vector2(origin.Left.ToSingle(), origin.Top.ToSingle()), Units, null, "", default);
            var bounds = Units.ConvertRect(new PhysicalRect(offset, box.Size));
            _list.Add(DrawingItemKind.Text, new TextPlacement(owner, bounds, Space.Matrix, source));
        }

        if (formula.FindBar(offset) is { } bar)
        {
            AddRule(owner, bar, CssValueKeyword.Solid, box.Style.TextColor, PlacementSides.Top);
        }
    }

    protected override void AddOutline(LayoutNode node, ComputedStyle style, List<PhysicalRect> rects)
    {
        AddOutline(PlacementOwner.Create(node, style), rects, (int)style.Border.OutlineWidth, (int)style.Border.OutlineOffset);
    }

    protected override void AddAreaOutline(AreaElement area, ComputedStyle style, PaintPath path)
    {
        var outline = new OutlinePlacement(
            new PlacementOwner(area, null, style),
            Units.ConvertRect(path.FindTightBounds()),
            Space.Matrix,
            [],
            ShapePath.Create(path, Units),
            (int)style.Border.OutlineWidth * Units.Scale,
            0);
        _list.Add(DrawingItemKind.Outline, outline);
    }

    protected override void AddSymbol(LayoutText symbol, PhysicalRect rect)
    {
        _list.Add(DrawingItemKind.Symbol, PlacementFactory.CreateSymbol(symbol, rect, Units, Space.Matrix));
    }

    protected override void AddText(LineText text)
    {
        if (_factory.FindItem(text.Block, text.BlockOffset, text.ItemIndex, Space) is not TextPlacement placement)
        {
            return;
        }

        var style = text.Style;
        var position = text.Position;
        var metrics = Fonts.GetMetrics(style);
        var origin = position.FindBaselineStart(metrics);
        var decorations = style.Text.Decorations;
        if (!decorations.IsEmpty)
        {
            var placer = new DecorationPlacer(style, position.Offset, position.Length.ToSingle(), text.BlockOffset, false);
            placement.Decorations = new DecorationFactory(placer, Fonts, Units, null)
                .Create(decorations, text.Boxes, text.Shape, origin, metrics.Ascent.ToSingle());
        }

        if (EmphasisPlacer.FindMarks(text.Item, text.BlockText, Fonts) is { } marks)
        {
            placement.EmphasisMarks = GlyphList.Create(marks, origin, Units);
        }

        _list.Add(DrawingItemKind.Text, placement);
    }

    protected override void AddCombinedText(LayoutNode node, TextPosition position)
    {
        var style = node.Style;
        var metrics = Fonts.GetMetrics(style);
        var origin = position.FindBaselineStart(metrics);
        var boxes = DecorationPlacer.FindBoxes(style, [], position, default, Fonts);
        var length = position.Length.ToSingle();
        var placer = new DecorationPlacer(style, position.Offset, length, default, false);
        var line = PaintRect.FromSize(
            position.Offset.Left.ToSingle(),
            position.Offset.Top.ToSingle(),
            length,
            (metrics.Ascent + metrics.Descent).ToSingle());
        var source = new TextSource(null, origin, Units, Units.ConvertMatrix(position.Rotation, Units), "", default);
        var placement = new TextPlacement(
            PlacementOwner.CreateForText(node, style),
            Units.ConvertRect(line.Transform(position.Rotation)),
            Space.Matrix,
            source)
        {
            Decorations = new DecorationFactory(placer, Fonts, Units, null).Create(style.Text.Decorations, boxes, null, origin, metrics.Ascent.ToSingle()),
        };
        if (EmphasisPlacer.FindMarkForCombinedText(style, Fonts) is { } mark)
        {
            placement.EmphasisMarks = GlyphList.Create(mark, origin, Units);
        }

        _list.Add(DrawingItemKind.Text, placement);
    }

    private static DrawnParts FindShadows(ComputedStyle style)
    {
        var parts = DrawnParts.None;
        foreach (var shadow in Shadow.Create(style.Effect.BoxShadow, style))
        {
            parts |= shadow.IsInset
                ? DrawnParts.InnerShadow
                : DrawnParts.OuterShadow;
        }

        return parts;
    }

    private static DrawnParts FindParts(ComputedStyle style, bool hasBackground, bool hasBorder)
    {
        var parts = FindShadows(style);
        if (hasBackground && BackgroundImages.HasBackground(style))
        {
            parts |= DrawnParts.Background;
        }

        // The image of a border has a width of its own, so it can also be visible if the border
        // does not have any width.
        var hasImage = style.Border.BorderImageSource is not CssKeywordValue;
        if (hasBorder && (hasImage || !style.Borders.IsZero || BorderPath.Exists(style)))
        {
            parts |= DrawnParts.Border;
        }

        return parts;
    }

    private BoxPlacement FindBox(BoxDecoration decoration)
    {
        return decoration.Block is { } block
            ? (BoxPlacement)_factory.FindItem(block, decoration.Offset, decoration.ItemIndex, Space)!
            : _factory.Find(decoration.Box, decoration.Offset, Space);
    }

    private void AddParts(BoxPlacement box, DrawnParts parts)
    {
        if (parts is not DrawnParts.None)
        {
            _list.Add(DrawingItemKind.Box, box, parts);
        }
    }

    // The owner is the column, section or row with the background. A color fills a whole cell, even
    // if the cell continues in other columns or rows.
    private void AddInCells(PlacementOwner owner, List<CellBackground> cells)
    {
        foreach (var cell in cells)
        {
            if (cell.Area.PaintRect.IsEmpty)
            {
                continue;
            }

            _list.Save();
            if (cell.Clip is { } clip)
            {
                Clip(clip);
            }

            _list.Add(DrawingItemKind.Box, PlacementFactory.CreateCellBackground(owner, cell, Space), DrawnParts.Background);
            _list.Restore();
        }
    }

    private void AddRule(PlacementOwner owner, PaintRect rect, CssValueKeyword lineStyle, CssColor color, PlacementSides side)
    {
        // With properties such as "column-rule-inset", the length of a line can be negative.
        if (rect.IsEmpty)
        {
            return;
        }

        var rule = new RulePlacement(
            owner,
            Units.ConvertRect(rect),
            Space.Matrix,
            CssKeywordValue.Create(lineStyle).ToString(),
            color.ToString(),
            side);
        _list.Add(DrawingItemKind.Rule, rule);
    }

    // The width and the distance are in the units of the layout.
    private void AddOutline(PlacementOwner owner, List<PhysicalRect> rects, int width, int distance)
    {
        var snappedRects = rects.ConvertAll(PaintRect.Snap);
        if (owner.Style!.Border.OutlineStyle is CssValueKeyword.Auto)
        {
            snappedRects.RemoveAll(static rect => rect.IsEmpty);
        }

        if (snappedRects.Count == 0)
        {
            return;
        }

        var bounds = snappedRects[0];
        foreach (var rect in snappedRects)
        {
            bounds = bounds.Unite(rect);
        }

        var outline = new OutlinePlacement(
            owner,
            Units.ConvertRect(bounds.Expand(distance + width)),
            Space.Matrix,
            [.. snappedRects.ConvertAll(Units.ConvertRect)],
            null,
            width * Units.Scale,
            distance * Units.Scale);
        _list.Add(DrawingItemKind.Outline, outline);
    }

    private void AddScrollbar(ScrollbarPlaces? places)
    {
        if (places is null)
        {
            return;
        }

        if (ScrollbarRules.HasCustomLook(places.Box))
        {
            AddCustomScrollbar(places);
            return;
        }

        var isOverlay = ScrollbarRules.IsOverlay(places.Box);
        var thumb = places.Thumb.IsEmpty
            ? default
            : Units.ConvertRect(places.FindVisibleThumb(isOverlay));
        var bar = new ScrollBarPlacement(
            PlacementOwner.Create(places.Box, places.Box.Style),
            Units.ConvertRect(places.Bar),
            Space.Matrix,
            places.State.IsHorizontal,
            isOverlay,
            Units.ConvertRect(places.Track),
            thumb,
            Units.ConvertRect(places.StartBackButton),
            Units.ConvertRect(places.EndForwardButton));
        _list.Add(DrawingItemKind.ScrollBar, bar);
    }

    private void AddCustomScrollbar(ScrollbarPlaces places)
    {
        AddScrollbarPart(places, ScrollbarPart.Bar, places.Bar);
        AddScrollbarPart(places, ScrollbarPart.StartBackButton, places.StartBackButton);
        AddScrollbarPart(places, ScrollbarPart.EndBackButton, places.EndBackButton);
        AddScrollbarPart(places, ScrollbarPart.StartForwardButton, places.StartForwardButton);
        AddScrollbarPart(places, ScrollbarPart.EndForwardButton, places.EndForwardButton);
        AddScrollbarPart(places, ScrollbarPart.Track, places.Track);
        if (places.HasThumb)
        {
            AddScrollbarPart(places, ScrollbarPart.BackTrack, places.BackTrack);
            AddScrollbarPart(places, ScrollbarPart.ForwardTrack, places.ForwardTrack);
            AddScrollbarPart(places, ScrollbarPart.Thumb, places.Thumb);
        }
    }

    private void AddScrollbarPart(ScrollbarPlaces places, ScrollbarPart part, PaintRect rect)
    {
        if (!rect.IsEmpty && places.FindStyle(part) is { } style)
        {
            AddArea(places.Box, ScrollbarPlaces.FindPseudoElement(part), style, rect);
        }
    }

    // A part with a style of its own is like an empty box with this size.
    private void AddArea(LayoutBox box, CssPseudoElement part, ComputedStyle style, PaintRect rect)
    {
        var owner = new PlacementOwner(PlacementOwner.Create(box, style).Element, PlacementOwner.FindName(part), style);
        AddParts(PlacementFactory.CreateArea(owner, rect, Space), FindParts(style, true, true));
    }

    private void AddCorner(LayoutBox box, CssPseudoElement part, DrawingItemKind kind, PaintRect rect, bool allowsStyle)
    {
        if (allowsStyle && ScrollbarRules.FindPartStyle(box, part) is { Box.Display.IsNone: false } style)
        {
            AddArea(box, part, style, rect);
            return;
        }

        var owner = new PlacementOwner(PlacementOwner.Create(box, box.Style).Element, PlacementOwner.FindName(part), null);
        _list.Add(kind, PlacementFactory.CreateArea(owner, rect, Space));
    }
}
