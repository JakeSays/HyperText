using System.Drawing;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;
using HyperText.Editing.Tables;
using HyperText.Style;

namespace HyperText.Editing.State;

/// <summary>The look of the selected cells, or of the one with the caret.</summary>
public sealed class TableState
{
    /// <summary>
    /// The color behind the content, or null if the cells do not have one or have several of them.
    /// </summary>
    public Color? CellBackground { get; }

    /// <summary>Whether lines are around the cells.</summary>
    public FormatState Border { get; }

    private TableState(EditSession session, TableSelection selection)
    {
        CssColor? background = null;
        var borderCount = 0;
        var isFirst = true;
        foreach (var cell in selection.Cells)
        {
            var style = session.Tree.GetStyle(cell);
            var color = style.Resolve(style.Background.BackgroundColor);
            if (isFirst)
            {
                background = color;
            }
            else if (background != color)
            {
                background = null;
            }

            isFirst = false;
            borderCount += HasBorder(style)
                ? 1
                : 0;
        }

        CellBackground = background is { Alpha: > 0 }
            ? ColorText.Parse(background.ToString())
            : null;
        Border = FindState(borderCount, selection.Cells.Count);
    }

    internal static TableState? Create(EditSession session)
    {
        return TableSelection.Find(session) is { } selection
            ? new TableState(session, selection)
            : null;
    }

    private static FormatState FindState(int borderCount, int cellCount)
    {
        if (borderCount == 0)
        {
            return FormatState.Off;
        }

        return borderCount == cellCount
            ? FormatState.On
            : FormatState.Mixed;
    }

    private static bool HasBorder(ComputedStyle style)
    {
        var border = style.Border;
        return IsVisible(border.BorderTopStyle)
            && IsVisible(border.BorderRightStyle)
            && IsVisible(border.BorderBottomStyle)
            && IsVisible(border.BorderLeftStyle);

        static bool IsVisible(CssValueKeyword line)
        {
            return line is not (CssValueKeyword.None or CssValueKeyword.Hidden);
        }
    }
}
