using System;
using System.Collections.Generic;
using Avalonia.Input;
using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Dom;
using Std.Html.Layout.Boxes;
using Std.Html.Painting.Pages;

namespace Std.Html.Controls.Messages;

// Chooses the shape of the mouse pointer, with the property "cursor" of the message or from what is under the mouse. All of this
// happens on the thread of the user interface.
internal static class PageCursors
{
    private static readonly Dictionary<StandardCursorType, Cursor> Cursors = [];

    public static Cursor Find(PageHit hit)
    {
        var keyword = hit.Style.User.Cursor switch
        {
            CssKeywordValue value => value.Keyword,

            // The last value of the list is always a word. Pictures from a message could confuse the user.
            CssListValue { Values: [.., CssKeywordValue value] } => value.Keyword,
            _ => CssValueKeyword.Auto,
        };
        return Create(keyword is CssValueKeyword.Auto or CssValueKeyword.Initial
            ? FindUsualType(hit)
            : GetType(keyword));
    }

    public static Cursor Create(StandardCursorType type)
    {
        if (!Cursors.TryGetValue(type, out var cursor))
        {
            cursor = new Cursor(type);
            Cursors.Add(type, cursor);
        }

        return cursor;
    }

    private static StandardCursorType FindUsualType(PageHit hit)
    {
        var isText = hit.Node is LayoutText { Source: Text } && hit.Node.Style.User.UserSelect is not CssValueKeyword.None;
        return isText
            ? StandardCursorType.Ibeam
            : StandardCursorType.Arrow;
    }

    private static StandardCursorType GetType(CssValueKeyword keyword)
    {
        switch (keyword)
        {
            case CssValueKeyword.Default:
            case CssValueKeyword.ContextMenu:
            case CssValueKeyword.None:
                // The mouse pointer always stays visible.
                return StandardCursorType.Arrow;
            case CssValueKeyword.Pointer:
                return StandardCursorType.Hand;
            case CssValueKeyword.Text:
            case CssValueKeyword.VerticalText:
                return StandardCursorType.Ibeam;
            case CssValueKeyword.Wait:
                return StandardCursorType.Wait;
            case CssValueKeyword.Progress:
                return StandardCursorType.AppStarting;
            case CssValueKeyword.Help:
                return StandardCursorType.Help;
            case CssValueKeyword.Cell:
            case CssValueKeyword.Crosshair:
            case CssValueKeyword.ZoomIn:
            case CssValueKeyword.ZoomOut:
                return StandardCursorType.Cross;
            case CssValueKeyword.Move:
            case CssValueKeyword.AllScroll:
            case CssValueKeyword.Grab:
            case CssValueKeyword.Grabbing:
                return StandardCursorType.SizeAll;
            case CssValueKeyword.NoDrop:
            case CssValueKeyword.NotAllowed:
                return StandardCursorType.No;
            case CssValueKeyword.Copy:
                return StandardCursorType.DragCopy;
            case CssValueKeyword.Alias:
                return StandardCursorType.DragLink;
            case CssValueKeyword.ColResize:
            case CssValueKeyword.EwResize:
                return StandardCursorType.SizeWestEast;
            case CssValueKeyword.RowResize:
            case CssValueKeyword.NsResize:
                return StandardCursorType.SizeNorthSouth;
            case CssValueKeyword.EResize:
                return StandardCursorType.RightSide;
            case CssValueKeyword.WResize:
                return StandardCursorType.LeftSide;
            case CssValueKeyword.NResize:
                return StandardCursorType.TopSide;
            case CssValueKeyword.SResize:
                return StandardCursorType.BottomSide;
            case CssValueKeyword.NeResize:
            case CssValueKeyword.NeswResize:
                return StandardCursorType.TopRightCorner;
            case CssValueKeyword.NwResize:
            case CssValueKeyword.NwseResize:
                return StandardCursorType.TopLeftCorner;
            case CssValueKeyword.SeResize:
                return StandardCursorType.BottomRightCorner;
            case CssValueKeyword.SwResize:
                return StandardCursorType.BottomLeftCorner;
            default:
                throw new ArgumentOutOfRangeException(nameof(keyword), keyword, "The keyword is not a cursor.");
        }
    }
}
