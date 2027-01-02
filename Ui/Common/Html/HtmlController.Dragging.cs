using System;
using System.Numerics;
using System.Threading.Tasks;
using HyperText.Layout.Positions;
using HyperText.Painting.Pages;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Input;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Common.Html;

// Dragging the selected part of the message to another place or program
public abstract partial class HtmlController
{
    // The mouse button that the user has pressed on the selection. A movement drags it, and a
    // release removes it.
    private PointerInput? _selectionPress;

    private protected bool IsDraggingSelection { get; private set; }

    // What other places can do with the selection
    private protected virtual TransferEffects SelectionEffects => TransferEffects.Copy;

    // The user drags something over the control. The result shows the effect of a drop at this
    // place. It is null if something around the control can use the content.
    internal virtual TransferEffects? DragOver(DropInput drop)
    {
        return null;
    }

    // The user drops something. The result shows how the control uses it, or is null as above.
    internal virtual TransferEffects? Drop(DropInput drop)
    {
        return null;
    }

    // The user does not drag anything over the control anymore.
    internal virtual void EndDrop()
    {
    }

    // The other place has the selection now. If the effect is a movement, it has to disappear here.
    private protected virtual void CompleteSelectionDrag(TransferEffects effect, long changeCount)
    {
    }

    // Whether the selection covers a point.
    private bool IsSelected(ViewPoint point)
    {
        if (CurrentPage is not { } page || FindSelection() is not { } selection)
        {
            return false;
        }

        var marks = new PageMarks();
        selection.AddTo(marks);
        return IsMarked(point, page, marks);
    }

    private protected bool IsMarked(ViewPoint point, RenderedPage page, PageMarks marks)
    {
        var scaling = Host.Scaling;
        var place = new Vector2((float)(point.X * scaling), (float)(point.Y * scaling));
        return MarkPainter.FindRects(page, marks).Exists(rect =>
            place.X >= rect.Left && place.X < rect.Right && place.Y >= rect.Top && place.Y < rect.Bottom);
    }

    // Whether the mouse is so far away from the place where the user has pressed it that this is a
    // movement. Hands are never completely still.
    private protected static bool IsMovement(PointerInput press, PointerInput pointer)
    {
        const double MinimumDistance = 4;
        var distance = pointer.Position - press.Position;
        return Math.Abs(distance.X) >= MinimumDistance || Math.Abs(distance.Y) >= MinimumDistance;
    }

    // What happens to dropped content. Moving is only usual within the same message, and everything
    // else stays where it comes from.
    private protected static TransferEffects FindDropEffect(DropInput drop, bool isFromDocument)
    {
        var copies = OperatingSystem.IsMacOS()
            ? InputModifiers.Alt
            : InputModifiers.Control;
        var effects = isFromDocument && !drop.Modifiers.HasFlag(copies)
            ? (ReadOnlySpan<TransferEffects>)[TransferEffects.Move, TransferEffects.Copy]
            : [TransferEffects.Copy, TransferEffects.Link, TransferEffects.Move];
        foreach (var effect in effects)
        {
            if (drop.AllowedEffects.HasFlag(effect))
            {
                return effect;
            }
        }

        return TransferEffects.None;
    }

    // The user has clicked the selection, but did not move it.
    private protected virtual void CompleteSelectionClick(PointerInput press)
    {
        StartDrag(press);
        EndDrag();
    }

    // The result is true if the mouse moves something that the user has pressed.
    private bool ContinueSelectionDrag(PointerInput pointer)
    {
        if (_selectionPress is not { } press)
        {
            return false;
        }

        if (IsMovement(press, pointer))
        {
            _selectionPress = null;
            _ = DragSelection();
        }

        return true;
    }

    private async Task DragSelection()
    {
        if (_loadedDocument is not { Document: { } document } loadedDocument || FindSelection() is not { } selection)
        {
            return;
        }

        var changeCount = document.ChangeCount;
        var markup = CreateSelectedMarkup(loadedDocument, selection, out var pictureUri);
        var picture = pictureUri is null
            ? null
            : loadedDocument.Images.EncodePixels(pictureUri);
        var content = new TransferContent(GetPlainText(selection), markup, picture);
        IsDraggingSelection = true;
        try
        {
            var effect = await Host.DragContent(content, SelectionEffects);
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
