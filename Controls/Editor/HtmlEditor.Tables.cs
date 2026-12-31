using Avalonia;
using Avalonia.Media;
using HyperText.Dom;
using HyperText.Editing.Tables;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;

namespace HyperText.Controls.Editor;

// Selecting cells of a table, and changing the widths of its columns with the mouse
public partial class HtmlEditor
{
    // The line after a column that the user drags, the start of the movement, and the distance so
    // far
    private ColumnLine? _columnLine;
    private Point _columnStart;
    private double _columnDistance;

    // If the user has selected something from one cell to another, all cells between them are
    // selected as a whole.
    private protected override PageSelection? CreateSelection(PageText text, DomPosition anchor, DomPosition focus)
    {
        if (_editor?.Session.FindCells() is not { } range)
        {
            return base.CreateSelection(text, anchor, focus);
        }

        return PageSelection.Create(
            text,
            range.Cells.ConvertAll<Element>(static cell => cell.Element),
            [.. range.Grid.Cells.FindAll(cell => !range.Cells.Contains(cell)).ConvertAll<Node>(static cell => cell.Element)]);
    }

    private ColumnLine? FindColumnLine(Point point)
    {
        const double Tolerance = 3;
        if (_editor is not { Session: { HasSelection: true } session } || CurrentPage is not { } page || !AllowFormatting || FindHit(point)?.Element is not { } element)
        {
            return null;
        }

        var scaling = GetScaling();
        var place = new PhysicalOffset(LayoutUnit.FromPixels((float)(point.X * scaling)), LayoutUnit.FromPixels((float)(point.Y * scaling)));
        return ColumnLine.Find(session.Tree, page.Text, page.Root, element, place, LayoutUnit.FromPixels((float)(Tolerance * scaling)));
    }

    private bool StartColumnResizing(Point point)
    {
        if (FindColumnLine(point) is not { } line)
        {
            return false;
        }

        _columnLine = line;
        _columnStart = point;
        _columnDistance = 0;
        InvalidateVisual();
        return true;
    }

    private void ContinueColumnResizing(ColumnLine line, Point point)
    {
        _columnDistance = line.LimitDistance((point.X - _columnStart.X) * GetScaling());
        InvalidateVisual();
    }

    // The message only changes at the end of the movement, so that this is a single step for the
    // user.
    private void CompleteColumnResizing(ColumnLine line)
    {
        const double MinimumDistance = 1;
        var distance = _columnDistance;
        StopColumnResizing();
        if (double.Abs(distance) >= MinimumDistance)
        {
            Execute(line.CreateCommand(distance));
        }
    }

    private void StopColumnResizing()
    {
        if (_columnLine is not null)
        {
            _columnLine = null;
            InvalidateVisual();
        }
    }

    private void DrawColumnLine(DrawingContext context, ColumnLine line)
    {
        var bounds = FindBounds(line.Area).Translate(new Vector(_columnDistance / GetScaling(), 0));
        context.DrawLine(FramePen, bounds.TopLeft, bounds.BottomLeft);
    }
}
