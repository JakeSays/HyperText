using System;
using System.Collections.Generic;
using Avalonia.Input;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Avalonia.Hosting;

// The mouse pointers of the operating system. All of this happens on the thread of the user
// interface.
internal static class PointerShapes
{
    private static readonly Dictionary<StandardCursorType, Cursor> Cursors = [];

    public static Cursor Find(PointerShape shape)
    {
        var type = GetType(shape);
        if (!Cursors.TryGetValue(type, out var cursor))
        {
            cursor = new Cursor(type);
            Cursors.Add(type, cursor);
        }

        return cursor;
    }

    // Avalonia does not have all of the shapes, so some of them become the most similar one.
    private static StandardCursorType GetType(PointerShape shape)
    {
        switch (shape)
        {
            case PointerShape.Default:
            case PointerShape.ContextMenu:
                return StandardCursorType.Arrow;
            case PointerShape.None:
                return StandardCursorType.None;
            case PointerShape.Pointer:
                return StandardCursorType.Hand;
            case PointerShape.Text:
            case PointerShape.VerticalText:
                return StandardCursorType.Ibeam;
            case PointerShape.Wait:
                return StandardCursorType.Wait;
            case PointerShape.Progress:
                return StandardCursorType.AppStarting;
            case PointerShape.Help:
                return StandardCursorType.Help;
            case PointerShape.Cell:
            case PointerShape.Crosshair:
            case PointerShape.ZoomIn:
            case PointerShape.ZoomOut:
                return StandardCursorType.Cross;
            case PointerShape.Move:
            case PointerShape.Scroll:
            case PointerShape.Grab:
            case PointerShape.Grabbing:
                return StandardCursorType.SizeAll;
            case PointerShape.NoDrop:
            case PointerShape.NotAllowed:
                return StandardCursorType.No;
            case PointerShape.Copy:
                return StandardCursorType.DragCopy;
            case PointerShape.Alias:
                return StandardCursorType.DragLink;
            case PointerShape.ResizeColumn:
            case PointerShape.ResizeHorizontal:
                return StandardCursorType.SizeWestEast;
            case PointerShape.ResizeRow:
            case PointerShape.ResizeVertical:
                return StandardCursorType.SizeNorthSouth;
            case PointerShape.ResizeRight:
                return StandardCursorType.RightSide;
            case PointerShape.ResizeLeft:
                return StandardCursorType.LeftSide;
            case PointerShape.ResizeTop:
                return StandardCursorType.TopSide;
            case PointerShape.ResizeBottom:
                return StandardCursorType.BottomSide;
            case PointerShape.ResizeTopRight:
            case PointerShape.ResizeRisingDiagonal:
                return StandardCursorType.TopRightCorner;
            case PointerShape.ResizeTopLeft:
            case PointerShape.ResizeFallingDiagonal:
                return StandardCursorType.TopLeftCorner;
            case PointerShape.ResizeBottomRight:
                return StandardCursorType.BottomRightCorner;
            case PointerShape.ResizeBottomLeft:
                return StandardCursorType.BottomLeftCorner;
            default:
                throw new ArgumentOutOfRangeException(nameof(shape), shape, "The shape is not defined.");
        }
    }
}
