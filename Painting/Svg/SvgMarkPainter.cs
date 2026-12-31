using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using HyperText.Dom.Svg;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Layout.Styles;
using HyperText.Layout.Svg;
using HyperText.Painting.Display;
using HyperText.Painting.Pages;
using HyperText.Style;

namespace HyperText.Painting.Svg;

// Draws the marks of the texts in SVG images, such as the selection.
internal sealed class SvgMarkPainter
{
    private readonly DisplayListBuilder _list;
    private readonly RenderedPage _page;
    private readonly PageMarks _marks;
    private readonly MarkColors _colors;
    private readonly SelectionStyles _selectionStyles;

    // Receives the marked rectangles in place of the list, if the caller only needs their places.
    private readonly List<PaintRect>? _rects;

    // Draws selected letters again, on top of the color behind them.
    private SvgPainter? _shapes;

    // Draws the marks of the HTML in an image.
    private readonly MarkPainter _pages;

    public SvgMarkPainter(
        MarkPainter pages,
        DisplayListBuilder list,
        RenderedPage page,
        PageMarks marks,
        MarkColors colors,
        SelectionStyles selectionStyles,
        List<PaintRect>? rects)
    {
        _pages = pages;
        _list = list;
        _page = page;
        _marks = marks;
        _colors = colors;
        _selectionStyles = selectionStyles;
        _rects = rects;
    }

    // The origin is the corner of the content of the box.
    public void Draw(SvgRootElement element, Vector2 origin)
    {
        var root = _page.Shapes.GetRoot(element);
        var transform = root.Transform * Matrix3x2.CreateTranslation(origin);
        _list.Save();
        _list.Transform(transform);
        DrawChildren(root, transform);
        _list.Restore();
    }

    private void DrawChildren(SvgContainer container, Matrix3x2 transform)
    {
        foreach (var child in container.Children)
        {
            if (child is SvgText text)
            {
                DrawText(text, transform);
            }
            else if (child is SvgForeignObject foreignObject)
            {
                DrawForeignObject(foreignObject, transform);
            }
            else if (child is SvgContainer { Children.Count: > 0 } innerContainer && RuntimeHelpers.TryEnsureSufficientExecutionStack())
            {
                _list.Save();
                _list.Transform(innerContainer.Transform);
                if (innerContainer.Clip is { } clip)
                {
                    _list.Clip(clip);
                }

                DrawChildren(innerContainer, innerContainer.Transform * transform);
                _list.Restore();
            }
        }
    }

    private void DrawForeignObject(SvgForeignObject element, Matrix3x2 outerTransform)
    {
        var firstRect = _rects?.Count ?? 0;
        var transform = element.BoxTransform * element.Transform;
        _list.Save();
        _list.Transform(transform);
        _pages.DrawForeignObject(element);
        _list.Restore();
        if (_rects is null)
        {
            return;
        }

        for (var i = firstRect; i < _rects.Count; i++)
        {
            _rects[i] = _rects[i].Transform(transform * outerTransform);
        }
    }

    private void DrawText(SvgText text, Matrix3x2 outerTransform)
    {
        if (text.IsCopy || _marks.FindMarks(text.Block) is not { } marks)
        {
            return;
        }

        _list.Save();
        _list.Transform(text.Transform);
        foreach (var fragment in text.Fragments)
        {
            if (!fragment.Span.IsVisible)
            {
                continue;
            }

            var transform = fragment.FindLineTransform(out _);
            foreach (var mark in marks)
            {
                if ((mark.Kind is MarkKind.Selection && !fragment.Span.Style.IsSelectable)
                    || fragment.FindArea(mark.Range, text.Block.InlineContent.Text) is not { } area)
                {
                    continue;
                }

                if (_rects is not null)
                {
                    _rects.Add(area.Transform(transform * text.Transform * outerTransform));
                    continue;
                }

                _list.Save();
                _list.Transform(transform);
                DrawMark(fragment, mark.Kind, area);
                _list.Restore();
            }
        }

        _list.Restore();
    }

    // The current coordinates are those of the line with the letters.
    private void DrawMark(SvgTextFragment fragment, MarkKind kind, PaintRect area)
    {
        switch (kind)
        {
            case MarkKind.Selection when FindSelectionStyle(fragment.Span) is { } style:
                DrawSelection(fragment, area, style);
                break;
            case MarkKind.Misspelling:
            case MarkKind.Composition:
                // The editor does not change the text of an image.
                break;
            case MarkKind.Selection:
            case MarkKind.Match:
            case MarkKind.CurrentMatch:
            case MarkKind.Caret:
                _list.Fill(area, _colors.GetColor(kind));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind is not defined.");
        }
    }

    // The colors of the document for selected content, or null for the usual ones. After a change
    // of all colors for a dark window, they do not fit.
    private SelectionStyle? FindSelectionStyle(SvgTextSpan span)
    {
        return _page.IsRecolored
            ? null
            : _selectionStyles.Find(span.Element);
    }

    private void DrawSelection(SvgTextFragment fragment, PaintRect area, SelectionStyle style)
    {
        var color = style.HasColors
            ? PaintColor.Create(style.BackgroundColor.Resolve(style.TextColor ?? fragment.Span.Style.TextColor))
            : _colors.GetColor(MarkKind.Selection);
        _list.Fill(area, color);

        // The usual color lets the user see the letters behind it.
        if (style.HasColors || style.Fill is not null || style.Stroke is not null)
        {
            _shapes ??= new SvgPainter(_list, _page.Shapes);
            _list.Clip(area);
            _shapes.DrawSelectedText(fragment, style);
        }
    }
}
