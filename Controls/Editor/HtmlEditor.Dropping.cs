using System;
using System.Collections.Immutable;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using HyperText.Controls.Clipboard;
using HyperText.Controls.Html;
using HyperText.Dom;
using HyperText.Editing.Carets;
using HyperText.Editing.Cleaning;
using HyperText.Editing.Commands;
using HyperText.Editing.Images;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;

namespace HyperText.Controls.Editor;

// Dropping content into the document
public partial class HtmlEditor
{
    private readonly EdgeScroller _dropScroller = new();

    // The place of the mouse in the container that scrolls, while the user drags something over the
    // message
    private Point? _dropPoint;

    // Whether the user has dropped the selection of this control into the same message.
    private bool _isSelectionMoved;

    /// <summary>
    /// The user has dropped or pasted files that the control cannot insert: files that are not
    /// pictures, folders, and pictures with more bytes than
    /// <see cref="HtmlLimits.MaximumPasteSize" />. The host decides what to do with them. A mail
    /// program usually attaches them.
    /// </summary>
    public event EventHandler<FilesReceivedEventArgs>? FilesReceived;

    private protected override DragDropEffects SelectionEffects => DragDropEffects.Copy | DragDropEffects.Move;

    private protected override void CompleteSelectionDrag(DragDropEffects effect, long changeCount)
    {
        var isMoved = _isSelectionMoved;
        _isSelectionMoved = false;
        if (effect is DragDropEffects.Move && !isMoved && Document?.ChangeCount == changeCount && HasSelection)
        {
            // Another program has the content now.
            Execute(EditCommands.DeleteBackward);
        }
    }

    // A click on the selected picture does not change anything.
    private protected override void CompleteSelectionClick(PointerPressedEventArgs press)
    {
        if (FindSelectedPicture() is null)
        {
            base.CompleteSelectionClick(press);
        }
    }

    private static void AcceptDrops()
    {
        DragDrop.AllowDropProperty.OverrideDefaultValue<HtmlEditor>(true);
        DragDrop.DragEnterEvent.AddClassHandler<HtmlEditor>(static (editor, e) => editor.OnDragOver(e));
        DragDrop.DragOverEvent.AddClassHandler<HtmlEditor>(static (editor, e) => editor.OnDragOver(e));
        DragDrop.DragLeaveEvent.AddClassHandler<HtmlEditor>(static (editor, _) => editor.EndDrop());
        DragDrop.DropEvent.AddClassHandler<HtmlEditor>(static (editor, e) => editor.OnDrop(e));
    }

    private void OnDragOver(DragEventArgs e)
    {
        e.Handled = true;
        e.DragEffects = FindEffect(e);
        if (e.DragEffects is DragDropEffects.None)
        {
            EndDrop();
            return;
        }

        if (FindScroller(Orientation.Vertical) is { } scroller)
        {
            _dropPoint = e.GetPosition(scroller);
            _dropScroller.Update(scroller, _dropPoint.Value);
        }

        ShowDropPlace(e.GetPosition(this));
    }

    private void OnDrop(DragEventArgs e)
    {
        e.Handled = true;
        e.DragEffects = FindEffect(e);
        var position = FindDropPosition(e.GetPosition(this));
        EndDrop();
        if (e.DragEffects is DragDropEffects.None || position is not { } target)
        {
            e.DragEffects = DragDropEffects.None;
            return;
        }

        var content = DroppedContent.Read(e.DataTransfer, Limits.MaximumPasteSize);
        Focus(NavigationMethod.Pointer);
        if (IsDraggingSelection && e.DragEffects is DragDropEffects.Move && content.Markup is { } markup)
        {
            _isSelectionMoved = true;
            _ = MoveSelection(ClipboardMarkup.Decode(markup), target);
            return;
        }

        _editor!.Session.SetCaret(target);
        ReportSelection();
        _ = InsertDropped(content);
    }

    private DragDropEffects FindEffect(DragEventArgs e)
    {
        return _editor is null || !DroppedContent.IsUsable(e.DataTransfer)
            ? DragDropEffects.None
            : FindDropEffect(e, IsDraggingSelection);
    }

    private DomPosition? FindDropPosition(Point point)
    {
        return FindHit(point)?.FindPosition() is { } position && CreateMover() is { } mover
            ? mover.CreatePosition(position, FindPagePlace(point)).Position
            : null;
    }

    private PhysicalOffset FindPagePlace(Point point)
    {
        var scaling = GetScaling();
        return new PhysicalOffset(LayoutUnit.FromPixels((float)(point.X * scaling)), LayoutUnit.FromPixels((float)(point.Y * scaling)));
    }

    // Draws a caret where the content would go. The selection stays, because the user can still
    // cancel this.
    private void ShowDropPlace(Point point)
    {
        _dropList = null;
        if (CurrentPage is { } page && FindDropPosition(point) is { } position && CreateFinder()?.Find(new CaretPosition(position)) is { } place)
        {
            var marks = new PageMarks();
            marks.SetCaret(place.Box.Node, place.Rect);
            _dropList = PaintMarks(page, marks, BlinkingCaret.FindColor(page, place));
        }

        UpdateTopList();
    }

    // The message has moved below the mouse.
    private void UpdateDropPlace()
    {
        if (_dropPoint is { } place && FindScroller(Orientation.Vertical)?.TranslatePoint(place, this) is { } point)
        {
            ShowDropPlace(point);
        }
    }

    private void EndDrop()
    {
        _dropScroller.Stop();
        _dropPoint = null;
        if (_dropList is not null)
        {
            _dropList = null;
            UpdateTopList();
        }
    }

    // The selection moves in one step, so that the user can also reverse this at once.
    private async Task MoveSelection(string markup, DomPosition position)
    {
        if (_editor is not { } editor || LoadedDocument is not { } loadedDocument)
        {
            return;
        }

        using var target = editor.Document.CreateRange();
        target.SetStart(position.Node, position.Offset);
        target.Collapse(true);
        var changeCount = editor.Document.ChangeCount;
        var source = await CleanForPaste(markup, loadedDocument, PasteMode.KeepFormatting);
        if (source.Markup.Length > 0 && _editor == editor && editor.Document.ChangeCount == changeCount)
        {
            await Task.Run(() => source.Images.ForEach(image => loadedDocument.AddImage(image)));
            if (Execute(new MoveSelectionCommand(source.Markup, target.Start)))
            {
                SelectInserted(editor, target.Start);
            }
        }
    }

    // Selects the content between a place and the caret, as other programs do after dropping
    // something.
    private void SelectInserted(DocumentEditor editor, DomPosition start)
    {
        if (_editor == editor && editor.Session is { HasSelection: true } session && start.CompareTo(session.End) < 0)
        {
            session.Select(start, session.End);
            ReportSelection();
        }
    }

    private async Task InsertDropped(DroppedContent content)
    {
        var editor = _editor!;
        using var place = editor.Document.CreateRange();
        place.SetStart(editor.Session.Start.Node, editor.Session.Start.Offset);
        place.Collapse(true);
        using var picture = content.Picture;
        if (!content.Files.IsEmpty)
        {
            await InsertFiles(content.Files);
            return;
        }

        if (!IsPastingPlainText)
        {
            var markup = content.Markup is null
                ? null
                : ClipboardMarkup.Decode(content.Markup);
            var isPictureBetter = picture is not null && (markup is null || CleanMarkup.IsSingleRemoteImage(markup));
            if ((isPictureBetter && await InsertBitmap(picture!)) || (markup is not null && await InsertHtml(markup, PasteMode)))
            {
                SelectInserted(editor, place.Start);
                return;
            }
        }

        if (_editor == editor && !string.IsNullOrEmpty(content.Text) && Execute(EditCommands.InsertText(content.Text)))
        {
            SelectInserted(editor, place.Start);
        }
    }

    private async Task<bool> InsertBitmap(Bitmap bitmap)
    {
        var file = await Task.Run(() => Encode(bitmap));
        return await InsertImage(file);
    }

    // Pictures become a part of the text, one after the other. The host gets everything else.
    private async Task InsertFiles(ImmutableArray<IStorageItem> items)
    {
        var others = ImmutableArray.CreateBuilder<IStorageItem>();
        foreach (var item in items)
        {
            var isInserted = !IsPastingPlainText
                && item is IStorageFile file
                && await ReadPicture(file) is { } content
                && await InsertImage(content, file.Name);
            if (!isInserted)
            {
                others.Add(item);
            }
        }

        if (others.Count > 0)
        {
            FilesReceived?.Invoke(this, new FilesReceivedEventArgs(others.DrainToImmutable()));
        }
    }

    // The result is null if the file is not a picture, is too large, or cannot be read.
    private async Task<byte[]?> ReadPicture(IStorageFile file)
    {
        const int HeaderSize = 1024;
        try
        {
            await using var stream = await file.OpenReadAsync();
            var header = new byte[HeaderSize];
            var headerSize = await stream.ReadAtLeastAsync(header, HeaderSize, false);
            if (ImageFileType.Find(header.AsSpan(0, headerSize)) is null)
            {
                return null;
            }

            using var content = new MemoryStream();
            content.Write(header, 0, headerSize);
            var buffer = new byte[HeaderSize * HeaderSize];
            while (await stream.ReadAsync(buffer) is > 0 and var count)
            {
                content.Write(buffer, 0, count);
                if (content.Length > Limits.MaximumPasteSize)
                {
                    return null;
                }
            }

            return content.ToArray();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
