using System;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Styles;
using HyperText.Painting.Pages;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Html;

// Chooses one of the usual shapes of the mouse pointer, with the property "cursor" of the message
// or from what is under the mouse.
internal static class PageCursors
{
    // The message can only hide the pointer if the host allows this.
    public static PointerShape Find(PageHit hit, bool canHide)
    {
        var keyword = hit.Style.User.Cursor switch
        {
            CssKeywordValue value => value.Keyword,

            // The last value of the list is always a word. It applies if none of the images before
            // it is available.
            CssListValue { Values: [.., CssKeywordValue value] } => value.Keyword,
            _ => CssValueKeyword.Auto,
        };
        return keyword switch
        {
            CssValueKeyword.Auto or CssValueKeyword.Initial => FindUsualShape(hit),
            CssValueKeyword.None when !canHide => PointerShape.Default,
            _ => GetShape(keyword),
        };
    }

    private static PointerShape FindUsualShape(PageHit hit)
    {
        return hit.IsText && hit.Style.IsSelectable
            ? PointerShape.Text
            : PointerShape.Default;
    }

    private static PointerShape GetShape(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.Default => PointerShape.Default,
            CssValueKeyword.None => PointerShape.None,
            CssValueKeyword.ContextMenu => PointerShape.ContextMenu,
            CssValueKeyword.Help => PointerShape.Help,
            CssValueKeyword.Pointer => PointerShape.Pointer,
            CssValueKeyword.Progress => PointerShape.Progress,
            CssValueKeyword.Wait => PointerShape.Wait,
            CssValueKeyword.Cell => PointerShape.Cell,
            CssValueKeyword.Crosshair => PointerShape.Crosshair,
            CssValueKeyword.Text => PointerShape.Text,
            CssValueKeyword.VerticalText => PointerShape.VerticalText,
            CssValueKeyword.Alias => PointerShape.Alias,
            CssValueKeyword.Copy => PointerShape.Copy,
            CssValueKeyword.Move => PointerShape.Move,
            CssValueKeyword.NoDrop => PointerShape.NoDrop,
            CssValueKeyword.NotAllowed => PointerShape.NotAllowed,
            CssValueKeyword.Grab => PointerShape.Grab,
            CssValueKeyword.Grabbing => PointerShape.Grabbing,
            CssValueKeyword.EResize => PointerShape.ResizeRight,
            CssValueKeyword.NResize => PointerShape.ResizeTop,
            CssValueKeyword.NeResize => PointerShape.ResizeTopRight,
            CssValueKeyword.NwResize => PointerShape.ResizeTopLeft,
            CssValueKeyword.SResize => PointerShape.ResizeBottom,
            CssValueKeyword.SeResize => PointerShape.ResizeBottomRight,
            CssValueKeyword.SwResize => PointerShape.ResizeBottomLeft,
            CssValueKeyword.WResize => PointerShape.ResizeLeft,
            CssValueKeyword.EwResize => PointerShape.ResizeHorizontal,
            CssValueKeyword.NsResize => PointerShape.ResizeVertical,
            CssValueKeyword.NeswResize => PointerShape.ResizeRisingDiagonal,
            CssValueKeyword.NwseResize => PointerShape.ResizeFallingDiagonal,
            CssValueKeyword.ColResize => PointerShape.ResizeColumn,
            CssValueKeyword.RowResize => PointerShape.ResizeRow,
            CssValueKeyword.AllScroll => PointerShape.Scroll,
            CssValueKeyword.ZoomIn => PointerShape.ZoomIn,
            CssValueKeyword.ZoomOut => PointerShape.ZoomOut,
            _ => throw new ArgumentOutOfRangeException(nameof(keyword), keyword, "The keyword is not a cursor."),
        };
    }
}
