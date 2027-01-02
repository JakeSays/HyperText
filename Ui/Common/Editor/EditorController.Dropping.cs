using System;
using System.Collections.Immutable;
using System.IO;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Editing.Carets;
using HyperText.Editing.Cleaning;
using HyperText.Editing.Commands;
using HyperText.Editing.Images;
using HyperText.Layout.Positions;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Html;
using HyperText.Ui.Common.Input;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Common.Editor;

// Dropping content into the document
public partial class EditorController
{
    private readonly EdgeScroller _dropScroller;

    // The place of the mouse in the container that scrolls, while the user drags something over the
    // message
    private ViewPoint? _dropPoint;

    // Whether the user has dropped the selection of this control into the same message.
    private bool _isSelectionMoved;

    // The user has dropped or pasted files that cannot be a part of the text.
    internal event Action<ImmutableArray<TransferFile>>? FilesReceived;

    private protected override TransferEffects SelectionEffects => TransferEffects.Copy | TransferEffects.Move;

    internal override TransferEffects? DragOver(DropInput drop)
    {
        var effect = FindEffect(drop);
        if (effect is TransferEffects.None)
        {
            EndDrop();
            return effect;
        }

        if (Host.FindScrollArea(ScrollAxis.Vertical) is { } scroller && scroller.ConvertFromControl(drop.Position) is { } place)
        {
            _dropPoint = place;
            _dropScroller.Update(scroller, place);
        }

        ShowDropPlace(drop.Position);
        return effect;
    }

    internal override TransferEffects? Drop(DropInput drop)
    {
        var effect = FindEffect(drop);
        var position = FindDropPosition(drop.Position);
        EndDrop();
        if (effect is TransferEffects.None || position is not { } target)
        {
            return TransferEffects.None;
        }

        Host.Focus(true);
        _isSelectionMoved = IsDraggingSelection && effect is TransferEffects.Move && drop.Source.Contains(TransferFormat.Markup);
        _ = InsertDropped(drop.Source, target);
        return effect;
    }

    internal override void EndDrop()
    {
        _dropScroller.Stop();
        _dropPoint = null;
        if (_dropList is not null)
        {
            _dropList = null;
            UpdateTopList();
        }
    }

    private protected override void CompleteSelectionDrag(TransferEffects effect, long changeCount)
    {
        var isMoved = _isSelectionMoved;
        _isSelectionMoved = false;
        if (effect is TransferEffects.Move && !isMoved && Document?.ChangeCount == changeCount && HasSelection)
        {
            // Another program has the content now.
            Execute(EditCommands.DeleteBackward);
        }
    }

    // A click on the selected picture does not change anything.
    private protected override void CompleteSelectionClick(PointerInput press)
    {
        if (FindSelectedPicture() is null)
        {
            base.CompleteSelectionClick(press);
        }
    }

    private TransferEffects FindEffect(DropInput drop)
    {
        var source = drop.Source;
        var isUsable = source.Contains(TransferFormat.Files)
            || source.Contains(TransferFormat.Markup)
            || source.Contains(TransferFormat.Picture)
            || source.Contains(TransferFormat.Text);
        return _editor is null || !isUsable
            ? TransferEffects.None
            : FindDropEffect(drop, IsDraggingSelection);
    }

    private DomPosition? FindDropPosition(ViewPoint point)
    {
        return FindHit(point)?.FindPosition() is { } position && CreateMover() is { } mover
            ? mover.CreatePosition(position, FindPlace(point)).Position
            : null;
    }

    // Draws a caret where the content would go. The selection stays, because the user can still
    // cancel this.
    private void ShowDropPlace(ViewPoint point)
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
        if (_dropPoint is { } place && Host.FindScrollArea(ScrollAxis.Vertical)?.ConvertToControl(place) is { } point)
        {
            ShowDropPlace(point);
        }
    }

    /// <summary>
    /// Moves the selected content to the place where the user has dropped it. This is one step for
    /// the user, who can also reverse it at once.
    /// </summary>
    /// <param name="markup">The HTML of the selected content.</param>
    /// <param name="position">The new place in the document.</param>
    /// <returns>The end of the operation.</returns>
    protected virtual async Task MoveSelection(string markup, DomPosition position)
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

    private async Task InsertDropped(TransferSource source, DomPosition target)
    {
        if (_isSelectionMoved)
        {
            if (await source.ReadMarkup(Limits.MaximumPasteSize) is { } movedMarkup)
            {
                await MoveSelection(movedMarkup, target);
                return;
            }

            _isSelectionMoved = false;
        }

        if (_editor is not { } editor)
        {
            return;
        }

        editor.Session.SetCaret(target);
        ReportSelection();
        using var place = editor.Document.CreateRange();
        place.SetStart(editor.Session.Start.Node, editor.Session.Start.Offset);
        place.Collapse(true);
        if (!source.Files.IsEmpty)
        {
            await InsertFiles(source.Files);
            return;
        }

        if (await InsertIntoSource(source))
        {
            return;
        }

        if (!IsPastingPlainText)
        {
            var markup = await source.ReadMarkup(Limits.MaximumPasteSize);
            var isPictureBetter = markup is null || CleanMarkup.IsSingleRemoteImage(markup);
            if ((isPictureBetter && await InsertPicture(source)) || (markup is not null && await InsertHtml(markup, PasteMode)))
            {
                SelectInserted(editor, place.Start);
                return;
            }
        }

        if (await source.ReadText() is { Length: > 0 } text && _editor == editor && Execute(EditCommands.InsertText(text)))
        {
            SelectInserted(editor, place.Start);
        }
    }

    /// <summary>
    /// Inserts content that the user has dropped into the text that the document is the view of,
    /// for example into a Markdown text. This class does not have such a text. The caret is at the
    /// place for the content already.
    /// </summary>
    /// <param name="source">The content.</param>
    /// <returns>
    /// True if the content is inserted, and false if the editor has to insert it into the document.
    /// </returns>
    protected virtual Task<bool> InsertIntoSource(TransferSource source)
    {
        return Task.FromResult(false);
    }

    // Pictures become a part of the text, one after the other. The host gets everything else.
    private async Task InsertFiles(ImmutableArray<TransferFile> files)
    {
        var others = ImmutableArray.CreateBuilder<TransferFile>();
        foreach (var file in files)
        {
            var isInserted = !IsPastingPlainText
                && !file.IsFolder
                && await ReadPicture(file) is { } content
                && await InsertImage(content, file.Name);
            if (!isInserted)
            {
                others.Add(file);
            }
        }

        if (others.Count > 0)
        {
            FilesReceived?.Invoke(others.DrainToImmutable());
        }
    }

    // The result is null if the file is not a picture, is too large, or cannot be read.
    private async Task<byte[]?> ReadPicture(TransferFile file)
    {
        const int HeaderSize = 1024;
        try
        {
            await using var stream = await file.OpenRead();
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
