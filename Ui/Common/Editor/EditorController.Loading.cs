using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;
using HyperText.Editing.Cleaning;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;
using HyperText.Editing.Images;
using HyperText.Layout.Loading;
using HyperText.Painting.Images;
using HyperText.Painting.Loading;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style.Rules;
using HyperText.Ui.Common.Html;

namespace HyperText.Ui.Common.Editor;

// Copies of other documents, which the user can change
internal partial class EditorController
{
    // Whether a copy keeps the style sheets and hidden elements of the original. Otherwise, the
    // style sheets become "style" attributes.
    private protected virtual bool KeepsOriginalCss => false;

    // The texts and pictures that the user cannot see. Only a copy with its original CSS can
    // contain them.
    private protected HashSet<Node> FindHiddenNodes(LoadedDocument loadedDocument)
    {
        var hiddenNodes = new HashSet<Node>();
        if (DocumentParts.FindSheets(loadedDocument.Document).Count == 0 || FindUpdatedPage() is not { } page)
        {
            return hiddenNodes;
        }

        var visibleNodes = VisibleContentFinder.Find(page).Nodes;
        foreach (var node in loadedDocument.Document.Body!.Descendants)
        {
            // The finder only knows an SVG image as a whole, so its texts always stay in it.
            var isVisible = node is not (Text or ImageElement)
                || IsInDrawing(node)
                || (page.Text.FindBox(node) is { } box && visibleNodes.Contains(box));
            if (!isVisible)
            {
                hiddenNodes.Add(node);
            }
        }

        return hiddenNodes;
    }

    private static bool IsInDrawing(Node node)
    {
        var ancestor = node.Parent;
        while (ancestor is not null and not SvgRootElement)
        {
            ancestor = ancestor.Parent;
        }

        return ancestor is not null;
    }

    // Displays a document with a clean copy of another one. A draft can be from this control, so
    // the parts that the control has created stay.
    private protected Task<LoadOutcome> LoadCopy(string original, string? uri, bool isDraft, Func<DocumentFragment, string> createMarkup)
    {
        ArgumentNullException.ThrowIfNull(original);
        var baseUri = DocumentUri.Normalize(uri);

        // A plain text does not have any CSS.
        var isPlainText = !AllowFormatting;
        var keepsCss = !isPlainText && KeepsOriginalCss;
        var defaultFormats = new Dictionary<InheritedFormat, string>(_options.DefaultFormats);

        // The URIs in the copy are complete, so the new document does not need one.
        return LoadDocument(CreateCopy, null);

        async Task<DocumentSource> CreateCopy(CancellationToken cancellationToken)
        {
            var limits = Limits;
            var settings = CreateOriginalSettings();
            var source = await CreateSource(original, baseUri, keepsCss, isDraft, null, null, createMarkup, cancellationToken);
            return isPlainText
                ? await Task.Run(() => ConvertToPlainText(source, defaultFormats, settings, limits, cancellationToken), cancellationToken)
                : source;
        }
    }

    // Cleans content for the editor. The filter can remove more of it. The existing images are
    // those of the document that the content becomes a part of, or null for a new document.
    private async Task<DocumentSource> CreateSource(
        string original,
        string? baseUri,
        bool keepsCss,
        bool isDraft,
        Action<DocumentFragment>? filter,
        ImageStore? existingImages,
        Func<DocumentFragment, string> createMarkup,
        CancellationToken cancellationToken)
    {
        var limits = Limits;
        var settings = CreateOriginalSettings();
        var source = new DocumentSource(original);
        using var loadedDocument = await Task.Run(() => Prepare(source, baseUri, settings, limits, true, cancellationToken), cancellationToken);
        await AddStyleSheets(loadedDocument, settings, cancellationToken);
        return await Task.Run(CopyOriginal, cancellationToken);

        DocumentSource CopyOriginal()
        {
            var page = loadedDocument.Render(settings, cancellationToken);
            var copy = keepsCss
                ? OriginalCopier.CreateCopy(loadedDocument.Styles, loadedDocument.Images.Selector, isDraft, cancellationToken)
                : new ContentCleaner(loadedDocument.Styles, page, loadedDocument.Images.Selector, isDraft).CreateCopy(cancellationToken);
            filter?.Invoke(copy);
            var embedder = new ImageEmbedder(existingImages);
            embedder.Embed(copy);
            return new DocumentSource(createMarkup(copy), embedder.Images, loadedDocument.ParseOutcome is HtmlParseOutcome.Complete);
        }
    }

    // The original looks as it does for the user, but always in its light version, and with
    // finished animations. The size of the text is the usual one, and the style sheet of the host
    // does not apply, because the reader of the new document has other settings.
    private PageSettings CreateOriginalSettings()
    {
        const double UsualScaling = 1;
        const double UsualFontSize = 16;
        var current = CreateSettings(Host.Size.Width);
        return new PageSettings(
            current.Width / current.Zoom,
            current.WindowHeight / current.Zoom,
            UsualScaling,
            UsualScaling,
            false,
            null,
            current.Fonts,
            UsualFontSize,
            null,
            false,
            null,
            current.ScrollbarKind,
            false,
            current.FieldTexts,
            current.HasImagePlaceholders,
            false);
    }

    // Loads the style sheets that the original refers to with the help of the host. Each of them
    // can refer to others.
    private async Task AddStyleSheets(LoadedDocument loadedDocument, PageSettings settings, CancellationToken cancellationToken)
    {
        if (ResourceProvider is not { } provider)
        {
            return;
        }

        var knownUris = new HashSet<string>(StringComparer.Ordinal);
        while (true)
        {
            var requests = new List<ResourceRequest>();
            foreach (var sheet in loadedDocument.Styles.ExternalSheets.MissingSheets.Values)
            {
                if (knownUris.Add(sheet.ResolvedUri))
                {
                    requests.Add(new ResourceRequest(ResourceKind.StyleSheet, sheet.Uri, sheet.ResolvedUri, null, null));
                }
            }

            if (requests.Count == 0)
            {
                return;
            }

            var contents = await Task.WhenAll(requests.ConvertAll(request => provider.LoadSafely(request, cancellationToken)));
            cancellationToken.ThrowIfCancellationRequested();
            for (var i = 0; i < requests.Count; i++)
            {
                var text = contents[i] is { } content
                    ? StyleSheetDecoder.Decode(content.Data.Span, content.Encoding)
                    : null;
                loadedDocument.Styles.AddExternalSheet(requests[i].ResolvedUri, text);
            }

            loadedDocument.Invalidate();
            await Task.Run(() => loadedDocument.Render(settings, cancellationToken), cancellationToken);
        }
    }
}
