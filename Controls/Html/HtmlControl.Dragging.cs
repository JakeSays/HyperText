using System;
using System.Numerics;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Input;
using HyperText.Controls.Clipboard;
using HyperText.Layout.Positions;
using HyperText.Painting.Pages;
using DataTransfer = Avalonia.Input.DataTransfer;

namespace HyperText.Controls.Html;

// Dragging the selected part of the message to another place or program
public abstract partial class HtmlControl
{
    // The mouse button that the user has pressed on the selection. A movement drags it, and a
    // release removes it.
    private PointerPressedEventArgs? _selectionPress;

    private protected bool IsDraggingSelection { get; private set; }

    // What other places can do with the selection
    private protected virtual DragDropEffects SelectionEffects => DragDropEffects.Copy;

    // The other place has the selection now. If the effect is a movement, it has to disappear here.
    private protected virtual void CompleteSelectionDrag(DragDropEffects effect, long changeCount)
    {
    }

    // Whether the selection covers a point.
    private bool IsSelected(Point point)
    {
        if (CurrentPage is not { } page || FindSelection() is not { } selection)
        {
            return false;
        }

        var marks = new PageMarks();
        selection.AddTo(marks);
        return IsMarked(point, page, marks);
    }

    private protected bool IsMarked(Point point, RenderedPage page, PageMarks marks)
    {
        var scaling = GetScaling();
        var place = new Vector2((float)(point.X * scaling), (float)(point.Y * scaling));
        return MarkPainter.FindRects(page, marks).Exists(rect =>
            place.X >= rect.Left && place.X < rect.Right && place.Y >= rect.Top && place.Y < rect.Bottom);
    }

    // Whether the mouse is so far away from the place where the user has pressed it that this is a
    // movement. Hands are never completely still.
    private protected bool IsMovement(PointerPressedEventArgs press, PointerEventArgs e)
    {
        const double MinimumDistance = 4;
        var distance = e.GetPosition(this) - press.GetPosition(this);
        return Math.Abs(distance.X) >= MinimumDistance || Math.Abs(distance.Y) >= MinimumDistance;
    }

    // What happens to dropped content. Moving is only usual within the same message, and everything
    // else stays where it comes from.
    private protected static DragDropEffects FindDropEffect(DragEventArgs e, bool isFromDocument)
    {
        var copies = OperatingSystem.IsMacOS()
            ? KeyModifiers.Alt
            : KeyModifiers.Control;
        var effects = isFromDocument && !e.KeyModifiers.HasFlag(copies)
            ? (ReadOnlySpan<DragDropEffects>)[DragDropEffects.Move, DragDropEffects.Copy]
            : [DragDropEffects.Copy, DragDropEffects.Link, DragDropEffects.Move];
        foreach (var effect in effects)
        {
            if (e.DragEffects.HasFlag(effect))
            {
                return effect;
            }
        }

        return DragDropEffects.None;
    }

    // The user has clicked the selection, but did not move it.
    private protected virtual void CompleteSelectionClick(PointerPressedEventArgs press)
    {
        StartDrag(press);
        EndDrag();
    }

    // The result is true if the mouse moves something that the user has pressed.
    private bool ContinueSelectionDrag(PointerEventArgs e)
    {
        if (_selectionPress is not { } press)
        {
            return false;
        }

        if (IsMovement(press, e))
        {
            _selectionPress = null;
            _ = DragSelection(press);
        }

        return true;
    }

    private async Task DragSelection(PointerPressedEventArgs press)
    {
        if (_loadedDocument is not { Document: { } document } loadedDocument || FindSelection() is not { } selection)
        {
            return;
        }

        var changeCount = document.ChangeCount;
        var item = CreateTransferItem(loadedDocument, selection, out var pictureUri);
        if (pictureUri is not null)
        {
            item.SetBitmap(ImageClipboard.CreateBitmap(loadedDocument.Images, pictureUri));
        }

        var data = new DataTransfer();
        data.Add(item);
        IsDraggingSelection = true;
        try
        {
            var effect = await DragDrop.DoDragDropAsync(press, data, SelectionEffects);
            if (_loadedDocument == loadedDocument)
            {
                CompleteSelectionDrag(effect, changeCount);
            }
        }
        finally
        {
            IsDraggingSelection = false;
        }
    }
}
