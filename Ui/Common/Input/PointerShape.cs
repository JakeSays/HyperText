namespace HyperText.Ui.Common.Input;

// The shapes of the mouse pointer, as in the CSS property "cursor". A toolkit chooses the most
// similar one of its own.
internal enum PointerShape
{
    Default,

    // The pointer is invisible.
    None,
    ContextMenu,
    Help,
    Pointer,
    Progress,
    Wait,
    Cell,
    Crosshair,
    Text,
    VerticalText,
    Alias,
    Copy,
    Move,
    NoDrop,
    NotAllowed,
    Grab,
    Grabbing,
    ResizeRight,
    ResizeTop,
    ResizeTopRight,
    ResizeTopLeft,
    ResizeBottom,
    ResizeBottomRight,
    ResizeBottomLeft,
    ResizeLeft,
    ResizeHorizontal,
    ResizeVertical,
    ResizeRisingDiagonal,
    ResizeFallingDiagonal,
    ResizeColumn,
    ResizeRow,
    Scroll,
    ZoomIn,
    ZoomOut,
}
