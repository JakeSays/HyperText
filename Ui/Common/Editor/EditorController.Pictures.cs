using System.Collections.Immutable;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Images;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Html;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Editor;

// Selecting a picture with the mouse, and changing its size
public partial class EditorController
{
    // The place of the selected picture, or null
    private ViewRect? _picture;

    // The handle that the user drags, the start of the movement, and the place of the picture so
    // far
    private ResizeHandle? _handle;
    private ViewPoint _handleStart;
    private ViewRect _newPicture;

    // Selects a picture, starts to change its size, or selects text.
    internal override bool PressPointer(PointerInput pointer)
    {
        var point = pointer.Position;
        var isUsual = pointer.IsLeftPressed && pointer.Modifiers is InputModifiers.None;
        if (isUsual && (StartResizing(point) || StartColumnResizing(point) || SelectPicture(point)))
        {
            Host.Focus(true);
            return true;
        }

        return base.PressPointer(pointer);
    }

    // Continues a selection, or changes the size of a picture.
    internal override bool MovePointer(PointerInput pointer)
    {
        var point = pointer.Position;
        if (_picture is { } picture && _handle is not null)
        {
            _newPicture = _handle.Resize(picture, point - _handleStart);
            Host.RequestDrawing();
            return true;
        }

        if (_columnLine is not null)
        {
            ContinueColumnResizing(_columnLine, point);
            return true;
        }

        base.MovePointer(pointer);
        if (FindHandle(point) is { } handle)
        {
            Host.ShowPointer(handle.Pointer);
        }
        else if (!pointer.IsLeftPressed && FindColumnLine(point) is not null)
        {
            Host.ShowPointer(PointerShape.ResizeColumn);
        }

        return false;
    }

    // Ends a selection, or sets the new size of a picture.
    internal override bool ReleasePointer(PointerInput pointer)
    {
        if (_columnLine is not null)
        {
            CompleteColumnResizing(_columnLine);
            return true;
        }

        if (_handle is null)
        {
            return base.ReleasePointer(pointer);
        }

        var hasMoved = _newPicture != _picture;
        StopResizing();
        if (hasMoved && FindSelectedPicture() is { } image)
        {
            var scale = Host.Scaling / _editor!.Session.Tree.GetStyle(image).EffectiveZoom;
            Execute(EditCommands.SetImageSize(_newPicture.Width * scale, _newPicture.Height * scale));
        }

        return true;
    }

    // Keeps the old size of a picture if the user cannot finish the movement.
    internal override void CancelPointer()
    {
        base.CancelPointer();
        StopResizing();
        StopColumnResizing();
    }

    // The new edge of a column, and the frame of the selected picture with its handles
    private protected override ImmutableArray<PageOutline> FindOutlines()
    {
        var outlines = ImmutableArray.CreateBuilder<PageOutline>();
        if (_columnLine is not null)
        {
            outlines.Add(new PageOutline(FindColumnBounds(_columnLine)));
        }

        if (_picture is not { } picture || !Host.IsFocused)
        {
            return outlines.DrainToImmutable();
        }

        if (_handle is not null)
        {
            outlines.Add(new PageOutline(_newPicture));
            return outlines.DrainToImmutable();
        }

        outlines.Add(new PageOutline(picture));
        foreach (var handle in ResizeHandle.All)
        {
            outlines.Add(new PageOutline(handle.FindArea(picture), true));
        }

        return outlines.DrainToImmutable();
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

    private ResizeHandle? FindHandle(ViewPoint point)
    {
        return _picture is { } picture && Host.IsFocused && AllowResizing
            ? ResizeHandle.Find(picture, point)
            : null;
    }

    private bool StartResizing(ViewPoint point)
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
            Host.RequestDrawing();
        }
    }

    // Selects the picture at a point, if there is any and it is not selected yet.
    private bool SelectPicture(ViewPoint point)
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
