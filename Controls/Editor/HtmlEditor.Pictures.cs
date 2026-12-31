using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using HyperText.Controls.Html;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Images;

namespace HyperText.Controls.Editor;

// Selecting a picture with the mouse, and changing its size
public partial class HtmlEditor
{
    private static readonly ImmutablePen FramePen = new(new ImmutableSolidColorBrush(Color.FromRgb(0x1E, 0x90, 0xFF)));

    // The place of the selected picture, or null
    private Rect? _picture;

    // The handle that the user drags, the start of the movement, and the place of the picture so
    // far
    private ResizeHandle? _handle;
    private Point _handleStart;
    private Rect _newPicture;

    /// <summary>
    /// Draws the visible part of the message, and the handles of the selected picture.
    /// </summary>
    /// <param name="context">The target.</param>
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (_columnLine is not null)
        {
            DrawColumnLine(context, _columnLine);
        }

        if (_picture is not { } picture || !IsFocused)
        {
            return;
        }

        if (_handle is not null)
        {
            context.DrawRectangle(null, FramePen, _newPicture);
            return;
        }

        context.DrawRectangle(null, FramePen, picture);
        foreach (var handle in ResizeHandle.All)
        {
            context.DrawRectangle(Brushes.White, FramePen, handle.FindArea(picture));
        }
    }

    /// <summary>Selects a picture, starts to change its size, or selects text.</summary>
    /// <param name="e">The place of the mouse and the button.</param>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        var point = e.GetPosition(this);
        var isUsual = e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && e.KeyModifiers is KeyModifiers.None;
        if (isUsual && (StartResizing(point) || StartColumnResizing(point) || SelectPicture(point)))
        {
            Focus(NavigationMethod.Pointer);
            e.Handled = true;
            return;
        }

        base.OnPointerPressed(e);
    }

    /// <summary>Continues a selection, or changes the size of a picture.</summary>
    /// <param name="e">The place of the mouse.</param>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        var point = e.GetPosition(this);
        if (_picture is { } picture && _handle is not null)
        {
            _newPicture = _handle.Resize(picture, point - _handleStart);
            InvalidateVisual();
            e.Handled = true;
            return;
        }

        if (_columnLine is not null)
        {
            ContinueColumnResizing(_columnLine, point);
            e.Handled = true;
            return;
        }

        base.OnPointerMoved(e);
        if (FindHandle(point) is { } handle)
        {
            Cursor = PageCursors.Create(handle.Cursor);
        }
        else if (!e.Properties.IsLeftButtonPressed && FindColumnLine(point) is not null)
        {
            Cursor = PageCursors.Create(StandardCursorType.SizeWestEast);
        }
    }

    /// <summary>Ends a selection, or sets the new size of a picture.</summary>
    /// <param name="e">The place of the mouse and the button.</param>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (_columnLine is not null)
        {
            CompleteColumnResizing(_columnLine);
            e.Handled = true;
            return;
        }

        if (_handle is null)
        {
            base.OnPointerReleased(e);
            return;
        }

        var hasMoved = _newPicture != _picture;
        StopResizing();
        e.Handled = true;
        if (hasMoved && FindSelectedPicture() is { } image)
        {
            var scale = GetScaling() / _editor!.Session.Tree.GetStyle(image).EffectiveZoom;
            Execute(EditCommands.SetImageSize(_newPicture.Width * scale, _newPicture.Height * scale));
        }
    }

    /// <summary>Keeps the old size of a picture if the user cannot finish the movement.</summary>
    /// <param name="e">Information about the change.</param>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        StopResizing();
        StopColumnResizing();
    }

    private ImageElement? FindSelectedPicture()
    {
        return _editor is { Session: { HasSelection: true } session }
            ? ImageCommand.FindSelected(session)
            : null;
    }

    // Finds the selected picture on the current page.
    private void UpdatePicture()
    {
        _picture = FindSelectedPicture() is { } image && CreateFinder()?.FindArea(image) is { } area
            ? FindBounds(area)
            : null;
        if (_picture is null)
        {
            StopResizing();
        }
    }

    private ResizeHandle? FindHandle(Point point)
    {
        return _picture is { } picture && IsFocused
            ? ResizeHandle.Find(picture, point)
            : null;
    }

    private bool StartResizing(Point point)
    {
        if (FindHandle(point) is not { } handle)
        {
            return false;
        }

        _handle = handle;
        _handleStart = point;
        _newPicture = _picture!.Value;
        return true;
    }

    private void StopResizing()
    {
        if (_handle is not null)
        {
            _handle = null;
            InvalidateVisual();
        }
    }

    // Selects the picture at a point, if there is any and it is not selected yet.
    private bool SelectPicture(Point point)
    {
        if (_editor is not { Session: { } session } || FindHit(point)?.Element is not ImageElement image || !session.Root.Contains(image))
        {
            return false;
        }

        if (FindSelectedPicture() == image)
        {
            // The user can drag it to another place.
            return false;
        }

        session.Select(DomPosition.GetBefore(image), DomPosition.GetAfter(image));
        ReportSelection();
        return true;
    }
}
