// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;
using HyperText.Layout.Backgrounds;
using HyperText.Layout.Borders;
using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Layout.Formulas;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Layers;
using HyperText.Layout.Outlines;
using HyperText.Layout.Pagination;
using HyperText.Layout.Planes;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Svg;
using HyperText.Layout.Tables;
using HyperText.Painting.Backgrounds;
using HyperText.Painting.Boxes;
using HyperText.Painting.Display;
using HyperText.Painting.Effects;
using HyperText.Painting.Formulas;
using HyperText.Painting.Outlines;
using HyperText.Painting.Pages;
using HyperText.Painting.Planes;
using HyperText.Painting.Scrolling;
using HyperText.Painting.Skia;
using HyperText.Painting.Svg;
using HyperText.Painting.Text;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Layers;

// Creates the display list of a page.
internal sealed partial class DocumentPainter : PageVisitor
{
    private readonly DisplayListBuilder _list;
    private readonly BackgroundPainter _backgrounds;
    private readonly BoxPainter _boxes;
    private readonly ScrollbarPainter _scrollbars;
    private readonly TablePainter _tables;
    private readonly TextPainter _texts;
    private readonly SvgPaintScene _scene;
    private readonly SvgPainter _shapes;

    // The effects of the elements around the current place
    private readonly Stack<EffectScope> _effects = new();

    // The area that the background of the page fills. It can be larger than the window.
    private PhysicalRect _pageRect;

    // The visible part of the document on a printed page, or null for everything else
    private PhysicalRect? _printedArea;

    // While the text of a box only serves as a mask, everything has this color.
    private PaintColor? _maskColor;

    protected override bool IsTextMask => _maskColor is not null;

    protected override bool IsTransformed
    {
        get => _backgrounds.IsTransformed;
        set => _backgrounds.IsTransformed = value;
    }

    protected override long MaximumRuledCellCount => _scene.Limits.MaximumRuledCellCount;

    private DocumentPainter(LayoutTree tree, SvgPaintScene shapes, DisplayListBuilder list)
        : base(tree)
    {
        _list = list;
        _backgrounds = new BackgroundPainter(_list, shapes, new PhysicalRect(tree.WindowPosition, tree.WindowSize));
        _boxes = new BoxPainter(_list, _backgrounds, shapes.Images);
        _scrollbars = new ScrollbarPainter(_list, _boxes);
        _tables = new TablePainter(_list, _backgrounds, DrawTextMask);
        _texts = new TextPainter(_list, shapes);
        _scene = shapes;
        _shapes = new SvgPainter(_list, shapes);
    }

    // The fragment is the result of the layout for the whole page. The size is that of the visible
    // page, which can be larger than the window.
    public static DisplayList Paint(LayoutTree tree, BoxFragment page, SvgPaintScene shapes, PhysicalSize pageSize, PaintColor? paperColor = null)
    {
        var painter = new DocumentPainter(tree, shapes, new DisplayListBuilder(shapes.Limits)) { _pageRect = new PhysicalRect(default, pageSize) };
        if (!tree.IsImage)
        {
            var color = paperColor ?? PaintColor.Create(DocumentCanvas.FindColor(tree.Document));
            painter._list.Fill(PaintRect.Snap(painter._pageRect), new SolidFill(color), default);
        }

        // The colors of the document never mix with what is behind the whole page.
        painter._list.Save();
        painter.VisitDocument(page);
        painter._list.IsolateBlending();
        painter._list.Restore();
        tree.FollowsWindow |= painter._backgrounds.HasFixedImages;
        return painter._list.Build();
    }

    // Draws single texts of a finished page once more, on top of something that covers them.
    public static DocumentPainter CreateForTexts(DisplayListBuilder list, RenderedPage page)
    {
        return new DocumentPainter(page.Tree, page.Shapes, list);
    }

    // Draws a text in a line again. The style can be another one than before, but it needs to have
    // the same font. The color is null for that of the style.
    public void DrawText(BoxFragment block, int index, PhysicalOffset offset, ComputedStyle style, PaintColor? color)
    {
        _maskColor = color;
        VisitText(block, index, offset, style);
        _maskColor = null;
    }

    // The parts of the document on several printed pages, as if these were a single one. The area
    // is the visible one, or null if it is not known.
    public static DisplayList PaintPages(SvgPaintScene shapes, List<PaintLayer> pages, PhysicalRect? area = null)
    {
        var painter = new DocumentPainter(shapes.Tree, shapes, new DisplayListBuilder(shapes.Limits)) { _printedArea = area };
        painter.VisitPages(pages);
        return painter._list.Build();
    }

    // Draws everything around the content of a printed page: the backgrounds of the paper and of
    // the document, the border of the page, and the boxes in its margins. The rectangle is the
    // place for the background of the document in the coordinates of its content, or null if the
    // document element does not have a box.
    public static void PaintPageBox(DisplayListBuilder list, SvgPaintScene shapes, PageFragment page, PhysicalRect? rootRect)
    {
        var painter = new DocumentPainter(shapes.Tree, shapes, list);
        var isVisible = page.Border.Style.Text.Visibility is CssValueKeyword.Visible;
        list.Save();
        list.Transform(page.CreateBorderTransform());
        if (isVisible)
        {
            painter.DrawPaper(page, rootRect);
        }

        list.Restore();

        // The boxes in the margins can be behind the page.
        var pageIndex = FindIndex(page.Border.Style);
        painter.DrawMarginBoxes(page, int.MinValue, pageIndex);
        list.Save();
        list.Transform(page.CreateBorderTransform());
        if (isVisible)
        {
            painter.DrawPageBox(page, rootRect);
        }

        list.Restore();
        painter.DrawMarginBoxes(page, pageIndex, int.MaxValue);
        if (OutlineCollector.IsVisible(page.Border.Style))
        {
            list.Save();
            list.Transform(page.CreateBorderTransform());
            OutlinePainter.Draw(list, page.Border.Style, [new PhysicalRect(default, page.Border.Size)]);
            list.Restore();
        }
    }

    // Draws the HTML inside an SVG image. The caller applies the transformation and the effects
    // of the element.
    public static void PaintForeignObject(DisplayListBuilder list, SvgPaintScene shapes, SvgForeignObject element)
    {
        var painter = new DocumentPainter(shapes.Tree, shapes, list);
        list.Save();
        list.Transform(element.BoxTransform);
        var area = BackgroundArea.Create(element.Box, new PhysicalRect(element.Offset, element.Box.Size));
        var effects = painter._shapes.Effects;
        var hasBackdrop = effects.BeginBackdrop(new BoxEffectTarget(element.Element, element.Style, area, null));
        painter.VisitBoxLayer(new PaintLayer(element.Box, element.Offset, null, null));
        if (hasBackdrop)
        {
            effects.EndBackdropContent();
            effects.EndBackdrop();
        }

        list.IsolateBlending();
        list.Restore();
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
        _list.Clip(rect);
    }

    protected override void Clip(BoxClip clip)
    {
        _list.Clip(clip);
    }

    protected override void Transform(Matrix4x4 matrix)
    {
        _list.Transform(matrix);
    }

    protected override PlaneRecorder StartSpace(Matrix4x4 matrix)
    {
        return new DrawingPlaneRecorder(_list, matrix, _scene.Limits.MaximumPlaneCount);
    }

    protected override void BeginEffects(PaintLayer layer, Element element, ImmutableArray<BackgroundArea> areas)
    {
        var target = layer.Kind is PaintLayerKind.Box
            ? new BoxEffectTarget(element, layer.Node.Style, areas[0], layer.Box)
            : new BoxEffectTarget(element, layer.Node.Style, areas, layer.Box, layer.Offset);
        _effects.Push(_shapes.Effects.Begin(target));
    }

    protected override void EndEffects()
    {
        _shapes.Effects.End(_effects.Pop());
    }

    protected override void AddPageBackground(ComputedStyle style, BoxFragment page, FragmentLink root)
    {
        var rootRect = new PhysicalRect(root.Offset, root.Fragment.Size);
        var area = new BackgroundArea(_pageRect, rootRect, default, default, BoxSides.All, BackgroundAreaKind.Document);
        _backgrounds.Draw(style, page.Style, area);
    }

    protected override void AddBox(BoxDecoration decoration)
    {
        var box = decoration.Box;
        var style = decoration.Style;
        var area = decoration.Area;
        var isUsualBox = decoration.Block is null && box.Node is not (LayoutTable or LayoutFieldset);
        if (isUsualBox && box.Scroll is { } scroll && BoxClips.FindOverflowClip(box, decoration.Offset) is { } scrollClip)
        {
            area = area.WithScrolledContent(scroll.ContentArea.Move(decoration.Offset - scroll.Position).Expand(box.Borders), scrollClip.GetArea());
        }

        if (isUsualBox && style.Rare.ControlAppearance is not ControlAppearance.None)
        {
            // The state of a form field is not a part of its box.
            _changeableCount++;
            _boxes.DrawControl(box, area);
            return;
        }

        _boxes.Draw(
            style,
            area,
            decoration.HasBackground,
            decoration.HasBorder,
            () => DrawTextMask(decoration),
            null,
            decoration.BorderGap,
            decoration.SharedBorders);
    }

    protected override void AddTablePart(BoxFragment part, PhysicalOffset offset)
    {
        _tables.DrawPart(part, offset);
    }

    protected override void AddColumnBackground(BoxFragment table, PhysicalOffset offset, TableColumnBox column)
    {
        _tables.DrawColumn(table, offset, column);
    }

    protected override void AddLineBackground(BoxFragment block, LineItem line, BackgroundArea area)
    {
        _backgrounds.Draw(line.Style, line.Style, area);
    }

    protected override void AddRule(LayoutNode node, PlacedRule rule)
    {
        var rect = rule.Rect;
        BorderLines.Draw(_list, (int)rect.Left, (int)rect.Top, (int)rect.Right, (int)rect.Bottom, rule.Side, rule.PaintColor, rule.LineStyle);
    }

    protected override void AddScrollbars(BoxFragment box, PhysicalOffset offset)
    {
        if (!_scene.Paper.IsPaper)
        {
            _scrollbarCount += box.Scrollbars is Scrollbars.None
                ? 0
                : 1;
            _scrollbars.Draw(box, offset);
        }
    }

    protected override void AddImage(LayoutReplaced image, BoxFragment box, PhysicalRect rect)
    {
        ImagePainter.Draw(_list, image, box, rect);
    }

    protected override void AddDrawing(SvgRootElement element, BoxFragment box, Vector2 origin)
    {
        // The shapes are not boxes, so their changes are not visible here.
        _changeableCount++;
        _shapes.DrawRoot(element, origin);
    }

    protected override void AddFormula(FormulaParts formula, BoxFragment box, PhysicalOffset offset)
    {
        FormulaPainter.Draw(_list, formula, offset, _scene.Paper.AdjustText(box.Style, PaintColor.Create(box.Style.TextColor)));
    }

    protected override void AddOutline(LayoutNode node, ComputedStyle style, List<PhysicalRect> rects)
    {
        OutlinePainter.Draw(_list, style, rects);
    }

    protected override void AddAreaOutline(AreaElement area, ComputedStyle style, PaintPath path)
    {
        _changeableCount++;
        FocusRingPainter.Draw(_list, style, path);
    }

    protected override void AddSymbol(LayoutText symbol, PhysicalRect rect)
    {
        _texts.DrawSymbol(symbol, rect);
    }

    protected override void AddText(LineText text)
    {
        _texts.Draw(text, _maskColor);
    }

    protected override void AddCombinedText(LayoutNode node, TextPosition position)
    {
        _texts.DrawCombinedDecorations(node.Style, position);
    }

    protected override void StartForeground(BoxFragment box, PhysicalOffset offset)
    {
        if (_scene.Paper.IsPaper)
        {
            PageLinks.AddBox(_list, box, offset);
        }
    }

    protected override void StartForeground(BoxFragment block, PhysicalOffset offset, int itemIndex)
    {
        if (_scene.Paper.IsPaper && OutlineCollector.IsFirstPart(block, itemIndex))
        {
            PageLinks.AddInline(_list, block, offset, itemIndex);
        }
    }

    // A half of a border next to a break hangs over the end of the page. It is not visible on the
    // other page.
    protected override void VisitSharedBorders(BoxFragment table, PhysicalOffset offset)
    {
        var isOnOtherPage = _printedArea is { } area && !area.Intersects(new PhysicalRect(offset, table.Size));
        if (!isOnOtherPage)
        {
            base.VisitSharedBorders(table, offset);
        }
    }

    // The property "z-index" always has an effect in the margins of a page.
    private static int FindIndex(ComputedStyle style)
    {
        return style.Box.ZIndex.IsAuto
            ? 0
            : (int)style.Box.ZIndex.Number;
    }

    // Draws the boxes in the margins of a page whose index is in this range. The range does not
    // include its end.
    private void DrawMarginBoxes(PageFragment page, int start, int end)
    {
        foreach (var box in page.MarginBoxes.OrderBy(static box => FindIndex(box.Fragment.Style)))
        {
            var index = FindIndex(box.Fragment.Style);
            if (index >= start && index < end)
            {
                VisitBoxLayer(new PaintLayer(box.Fragment, box.Offset, null, null));
            }
        }
    }

    // The background in the rules for the page itself also fills the margins.
    private void DrawPaper(PageFragment page, PhysicalRect? rootRect)
    {
        var border = page.Border;
        if (BackgroundImages.HasBackground(border.Style))
        {
            var imageRect = new PhysicalRect(default, rootRect?.Size ?? page.Content.Size);
            var area = new BackgroundArea(page.PaperRect, imageRect, border.Borders, border.Padding, BoxSides.All, BackgroundAreaKind.Paper);
            _backgrounds.Draw(border.Style, border.Style, area);
        }
    }

    // Draws the border of a page, and the background of the document inside it.
    private void DrawPageBox(PageFragment page, PhysicalRect? rootRect)
    {
        var border = page.Border;
        var rect = new PhysicalRect(default, border.Size);
        _boxes.Draw(border.Style, new BackgroundArea(rect, border.Borders, border.Padding), false, true, null, DrawDocumentBackground);

        void DrawDocumentBackground()
        {
            if (rootRect is { } imageRect && PageBackground?.RenderingData is ElementStyle { Style: var style })
            {
                var area = new BackgroundArea(rect, imageRect, border.Borders, border.Padding, BoxSides.All, BackgroundAreaKind.Document);
                var headerEnd = FindHeaderEnd(page.Content);
                if (headerEnd == LayoutUnit.Zero)
                {
                    _backgrounds.Draw(style, border.Style, area);
                    return;
                }

                // Behind the header, the color would shine through at the edges, because they can
                // be between two pixels.
                var start = border.Borders.Top + border.Padding.Top + headerEnd;
                var size = new PhysicalSize(border.Size.Width, LayoutUnit.Max(border.Size.Height - start, LayoutUnit.Zero));
                _list.Save();
                _list.Clip(PaintRect.FromExactRect(new PhysicalRect(new PhysicalOffset(LayoutUnit.Zero, start), size)));
                _backgrounds.Draw(style, border.Style, area);
                _list.Restore();
            }
        }
    }

    // The height of the header on a page, which the application has put above the document. It is
    // zero for vertical text.
    private static LayoutUnit FindHeaderEnd(BoxFragment content)
    {
        var end = LayoutUnit.Zero;
        if (content.Node.Tree.Header is not { } header || !content.Style.Direction.IsHorizontal)
        {
            return end;
        }

        foreach (var child in content.Children)
        {
            if (child.Fragment.Node.Tree == header)
            {
                end = LayoutUnit.Max(end, child.Offset.Top + child.Fragment.Size.Height);
            }
        }

        return end;
    }

    // Draws only the letters in a box, for a background that is visible in them.
    private void DrawTextMask(BoxFragment box, PhysicalOffset offset)
    {
        var previousColor = _maskColor;
        _maskColor = PaintColor.Black;
        VisitAllPhases(box, offset);
        _maskColor = previousColor;
    }

    private void DrawTextMask(BoxDecoration decoration)
    {
        var previousColor = _maskColor;
        _maskColor = PaintColor.Black;
        VisitLetters(decoration);
        _maskColor = previousColor;
    }
}
