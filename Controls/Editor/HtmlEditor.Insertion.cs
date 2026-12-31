using System;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Controls.Html;
using HyperText.Dom;
using HyperText.Editing.Cleaning;
using HyperText.Editing.Commands;
using HyperText.Editing.Images;
using HyperText.Layout.Boxes;

namespace HyperText.Controls.Editor;

// Content from the host
public partial class HtmlEditor
{
    /// <summary>
    /// Replaces the selection by HTML from the host. Scripts, hidden text and the like are left
    /// out, as in pasted content. The work happens in the background, and the user can go on
    /// writing in the meantime.
    /// </summary>
    /// <param name="markup">The HTML text.</param>
    /// <param name="mode">What the content keeps of its look.</param>
    /// <returns>
    /// False if the text does not contain anything, or if the message was exchanged in the
    /// meantime.
    /// </returns>
    public Task<bool> InsertHtml(string markup, PasteMode mode = PasteMode.KeepFormatting)
    {
        ArgumentNullException.ThrowIfNull(markup);
        return InsertLater(async message =>
        {
            var source = await CleanForPaste(markup, message, mode);
            if (source.Markup.Length == 0)
            {
                return null;
            }

            if (mode is PasteMode.PlainText && AllowFormatting)
            {
                var settings = CreateOriginalSettings();
                var limits = Limits;
                return EditCommands.InsertText(await Task.Run(() => FindText(source, settings, limits)));
            }

            await Task.Run(() => source.Images.ForEach(image => message.AddImage(image)));
            return new InsertContentCommand(source.Markup);
        });
    }

    /// <summary>
    /// Replaces the selection by a picture, which becomes a part of the message. A picture that is
    /// too wide is displayed in a smaller size, but the file stays the same.
    /// </summary>
    /// <param name="file">The content of the file. It must not change after this.</param>
    /// <param name="fileName">
    /// The name for the readers of the message, which does not contain a folder, or null.
    /// </param>
    /// <param name="alternativeText">
    /// What the picture shows, for readers who cannot see it, or null.
    /// </param>
    /// <param name="maximumWidth">
    /// The largest width in pixels of the message, or null for the width of the place with the
    /// caret. This place is as wide as the window, and the readers of the message have other
    /// windows.
    /// </param>
    /// <returns>
    /// False if the file is not a picture that the control can display, if the message is a plain
    /// text, or if the message was exchanged in the meantime.
    /// </returns>
    public Task<bool> InsertImage(ReadOnlyMemory<byte> file, string? fileName = null, string? alternativeText = null, double? maximumWidth = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumWidth ?? 1, nameof(maximumWidth));
        return InsertLater(async message =>
        {
            if (!AllowFormatting || ImageFileType.Find(file.Span) is not { } type)
            {
                return null;
            }

            var image = EmbeddedImage.Create(file, type, message.GetEmbeddedImages().Length + 1, fileName);
            var content = await Task.Run(() => message.AddImage(image));
            var width = maximumWidth ?? FindAvailableWidth();
            return content is null
                ? null
                : new InsertImageCommand(image.Uri, content.Width, content.Height, width, alternativeText);
        });
    }

    // The width of the block with the caret in pixels of the document
    private double FindAvailableWidth()
    {
        if (CurrentPage is not { } page)
        {
            return FallbackWidth;
        }

        for (var node = _editor?.Session.Start.Node; node is not null; node = node.Parent)
        {
            if (page.Text.FindBox(node) is LayoutBlock { LatestResult: { } result })
            {
                var box = result.Box;
                var width = box.Size.Width - box.Borders.HorizontalSum - box.ScrollbarRoom.HorizontalSum - box.Padding.HorizontalSum;
                return width.ToSingle() / page.Tree.PageScale;
            }
        }

        return FallbackWidth;
    }

    // Runs a command that needs some time for its preparation. The user can write in the meantime,
    // so the place moves along with everything that comes before it.
    private async Task<bool> InsertLater(Func<LoadedDocument, Task<EditCommand?>> prepare)
    {
        if (_editor is not { } editor || LoadedDocument is not { } loadedDocument)
        {
            return false;
        }

        using var place = editor.Document.CreateRange();
        var session = editor.Session;
        place.SetEnd(session.End.Node, session.End.Offset);
        place.SetStart(session.Start.Node, session.Start.Offset);
        var command = await prepare(loadedDocument);
        if (command is null || _editor != editor)
        {
            return false;
        }

        session.Select(place.Start, place.End);
        return Execute(command);
    }

    private Task<DocumentSource> CleanForPaste(string markup, LoadedDocument target, PasteMode mode)
    {
        return Clean(markup, target, content => PasteFilter.Apply(content, mode));
    }

    // Prepares content for the document. The result is empty if nothing is left, or if the work
    // lasts too long.
    private protected async Task<DocumentSource> Clean(string markup, LoadedDocument target, Action<DocumentFragment>? filter)
    {
        var limits = Limits;
        var isPlainText = !AllowFormatting;
        var settings = CreateOriginalSettings();
        using var timeout = new CancellationTokenSource(limits.MaximumLoadTime);
        try
        {
            var source = await CreateSource(markup, null, false, false, filter, target.Images, CleanMarkup.Write, timeout.Token);
            return isPlainText && source.Markup.Length > 0
                ? await Task.Run(() => ConvertToPlainText(source, null, settings, limits, timeout.Token), timeout.Token)
                : source;
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            return new DocumentSource("");
        }
    }
}
