using HyperText.Dom;
using HyperText.Editing.Tables;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Ui.Common.Geometry;

namespace HyperText.Ui.Common.Editor;

// Selecting cells of a table, and changing the widths of its columns with the mouse
public partial class EditorController
{
    // The line after a column that the user drags, the start of the movement, and the distance so
    // far
    private ColumnLine? _columnLine;
    private ViewPoint _columnStart;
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

    private ColumnLine? FindColumnLine(ViewPoint point)
    {
        const double Tolerance = 3;
        if (!AllowResizing || _editor is not { Session: { HasSelection: true } session } || CurrentPage is not { } page || !AllowFormatting || FindHit(point)?.Element is not { } element)
        {
            return null;
        }

        var scaling = Host.Scaling;
        var place = new PhysicalOffset(LayoutUnit.FromPixels((float)(point.X * scaling)), LayoutUnit.FromPixels((float)(point.Y * scaling)));
        return ColumnLine.Find(session.Tree, page.Text, page.Root, element, place, LayoutUnit.FromPixels((float)(Tolerance * scaling)));
    }

    private bool StartColumnResizing(ViewPoint point)
    {
        if (FindColumnLine(point) is not { } line)
        {
            return false;
        }

        _columnLine = line;
        _columnStart = point;
        _columnDistance = 0;
        Host.RequestDrawing();
        return true;
    }

    private void ContinueColumnResizing(ColumnLine line, ViewPoint point)
    {
        _columnDistance = line.LimitDistance((point.X - _columnStart.X) * Host.Scaling);
        Host.RequestDrawing();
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
            Host.RequestDrawing();
        }
    }

    // The place where the user has moved the line to. It does not have a width.
    private ViewRect FindColumnBounds(ColumnLine line)
    {
        var bounds = FindBounds(line.Area).Translate(new ViewVector(_columnDistance / Host.Scaling, 0));
        return new ViewRect(bounds.Left, bounds.Top, 0, bounds.Height);
    }
}
