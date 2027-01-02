using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Layout.Loading;
using HyperText.Painting.Loading;
using HyperText.Parsing;
using HyperText.Style;
using HyperText.Style.Rules;
using HyperText.Ui.Common.Hosting;

namespace HyperText.Ui.Common.Html;

// Loading messages, and the files that they refer to
public abstract partial class HtmlController
{
    // The URIs of style sheets that the host already knows about
    private readonly HashSet<string> _requestedSheets = new(StringComparer.Ordinal);

    // The preparation of the next message, while it runs
    private CancellationTokenSource? _preparation;

    // The settings of the last layout. The next message is prepared for the same ones.
    private PageSettings? _settings;

    // How many files of the current message the host still has to deliver
    private int _pendingFileCount;

    private bool _isUpdatePending;

    internal bool ShowImagePlaceholders
    {
        get;
        set => ChangeLook(ref field, value);
    } = true;

    internal bool IsLoadingResources
    {
        get;
        private set
        {
            if (field != value)
            {
                field = value;
                IsLoadingResourcesChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    internal event EventHandler? IsLoadingResourcesChanged;

    internal void ReloadResources()
    {
        if (_loadedDocument is null)
        {
            return;
        }

        _requestedSheets.Clear();
        _loadedDocument.Styles.ForgetFailedSheets();
        _loadedDocument.Images.ForgetFailures();
        _loadedDocument.Images.IsBlocking = ResourceProvider is null;
        _loadedDocument.Fonts.IsBlocking = ResourceProvider is null;
        _loadedDocument.Fonts.ForgetFailures();
        _loadedDocument.Invalidate();
        ScheduleUpdate();
    }

    // Removes the current message, and stops the preparation of another one.
    private protected void RemoveDocument()
    {
        _preparation?.Cancel();
        _preparation = null;
        Show(null);
    }

    // Displays a message. The caller supplies its text, and everything else happens in the
    // background.
    private protected async Task<LoadOutcome> LoadDocument(Func<CancellationToken, Task<DocumentSource>> createSource, string? uri)
    {
        // The setting has to be valid before anything starts.
        var baseUri = DocumentUri.Normalize(uri);
        var limits = Limits;

        // The host can have changed something since the last layout, which only knows the width.
        var settings = CreateSettings(_settings?.Width ?? Host.Size.Width);
        var isBlocking = ResourceProvider is null;
        _preparation?.Cancel();
        var preparation = new CancellationTokenSource(limits.MaximumLoadTime);
        _preparation = preparation;
        LoadedDocument? loadedDocument = null;
        var isSourceComplete = true;
        try
        {
            var source = await createSource(preparation.Token);
            isSourceComplete = source.IsComplete;
            loadedDocument = await Task.Run(() => Prepare(source, baseUri, settings, limits, isBlocking, preparation.Token));
        }
        catch (OperationCanceledException) when (preparation.IsCancellationRequested)
        {
            // The message is empty in this case, and the reason decides about the rest.
        }

        var isCurrent = _preparation == preparation;
        preparation.Dispose();
        if (!isCurrent)
        {
            loadedDocument?.Dispose();
            return LoadOutcome.Canceled;
        }

        _preparation = null;
        Show(loadedDocument);
        return loadedDocument switch
        {
            null => LoadOutcome.TimedOut,
            { ParseOutcome: HtmlParseOutcome.Complete } when isSourceComplete => LoadOutcome.Complete,
            _ => LoadOutcome.Incomplete,
        };
    }

    // Displays a document of the host, which can use the files of the current one.
    private protected Task<LoadOutcome> LoadHostDocument(Document document, string? uri, bool keepsFiles)
    {
        StyleEngine.PrepareDocument(document);
        var files = keepsFiles && _loadedDocument is { } current
            ? new LoadedFiles(current)
            : null;
        return LoadDocument(_ => Task.FromResult(new DocumentSource(document, files)), uri);
    }

    // Runs in the background, so nothing in here can use the control.
    private protected static LoadedDocument Prepare(
        DocumentSource source,
        string? baseUri,
        PageSettings settings,
        HtmlLimits limits,
        bool isBlocking,
        CancellationToken cancellationToken)
    {
        var document = source.Document;
        var outcome = HtmlParseOutcome.Complete;
        if (document is null)
        {
            var result = new HtmlParser(limits.Parser).ParseDocument(source.Markup, cancellationToken);
            document = result.Document;
            outcome = result.Outcome;
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (baseUri is not null)
        {
            document.Uri = baseUri;
        }

        // The URIs of links and the order of Hebrew letters can depend on it.
        if (source.Encoding is { } encoding)
        {
            document.Encoding = encoding;
        }

        var loadedDocument = new LoadedDocument(document, outcome, settings, limits, source.Document is not null);
        loadedDocument.Images.IsBlocking = isBlocking;
        loadedDocument.Fonts.IsBlocking = isBlocking;
        source.Files?.CopyTo(loadedDocument);
        foreach (var image in source.Images)
        {
            loadedDocument.AddImage(image);
        }

        loadedDocument.Render(settings, cancellationToken);
        return loadedDocument;
    }

    private void Show(LoadedDocument? loadedDocument)
    {
        EndDrag();
        StopMovements();
        _pressedAnimation = null;
        _animations.ChangeImages(loadedDocument?.Images);
        WatchDocument(_loadedDocument, loadedDocument);
        _loadedDocument?.Dispose();
        _loadedDocument = loadedDocument;
        _hoveredTarget = null;
        _pressedPart = null;
        _activeTarget = null;
        _scrollAnchor = null;
        _requestedSheets.Clear();
        _pendingFileCount = 0;
        IsLoadingResources = loadedDocument is not null;
        OnDocumentChanged();
        Host.ScreenReader?.ScheduleUpdate();
        ClearHover();
        ClearSearch();
        ReportSelection();
        Host.RequestLayout();
        Host.RequestDrawing();
        ScheduleUpdate();
    }

    // The control displays another message or none from now on.
    private protected virtual void OnDocumentChanged()
    {
    }

    // The document has changed, and the page follows with the next layout.
    private protected void UpdatePage()
    {
        _loadedDocument?.ApplyChanges();
        Host.RequestLayout();
        Host.RequestDrawing();
    }

    // Requests everything from the host that the last layout was missing.
    private void RequestFiles(LoadedDocument loadedDocument)
    {
        if (ResourceProvider is not { } provider)
        {
            return;
        }

        foreach (var request in loadedDocument.Images.DequeueRequests())
        {
            _ = AddFile(loadedDocument, AddImage(loadedDocument, provider, request));
        }

        foreach (var request in loadedDocument.Styles.ExternalSheets.MissingSheets.Values)
        {
            if (_requestedSheets.Add(request.ResolvedUri))
            {
                var sheetRequest = new ResourceRequest(ResourceKind.StyleSheet, request.Uri, request.ResolvedUri);
                _ = AddFile(loadedDocument, AddStyleSheet(loadedDocument, provider, sheetRequest));
            }
        }

        foreach (var request in loadedDocument.Fonts.DequeueRequests())
        {
            _ = AddFile(loadedDocument, AddFont(loadedDocument, provider, request));
        }
    }

    // Counts a file until it has arrived.
    private async Task AddFile(LoadedDocument loadedDocument, Task loading)
    {
        if (loading.IsCompletedSuccessfully)
        {
            return;
        }

        _pendingFileCount++;
        ScheduleUpdate();
        await loading;
        if (_loadedDocument == loadedDocument)
        {
            _pendingFileCount--;
            ScheduleUpdate();
        }
    }

    private async Task AddImage(LoadedDocument loadedDocument, ResourceProvider provider, ResourceRequest request)
    {
        var lifetime = loadedDocument.Lifetime;
        var content = await provider.LoadSafely(request, lifetime);
        if (lifetime.IsCancellationRequested)
        {
            return;
        }

        if (content is null)
        {
            loadedDocument.Images.AddFailure(request.ResolvedUri);
        }
        else if (content == ResourceContent.NotDownloaded)
        {
            loadedDocument.Images.Postpone(request.ResolvedUri);
        }
        else
        {
            // Large images need a while, so this happens in the background as well.
            await Task.Run(() => loadedDocument.Images.Add(request.ResolvedUri, content.Data));
        }

        if (!lifetime.IsCancellationRequested)
        {
            _isPointerOutdated = true;
            loadedDocument.Invalidate();
            ScheduleUpdate();
        }
    }

    private async Task AddStyleSheet(LoadedDocument loadedDocument, ResourceProvider provider, ResourceRequest request)
    {
        var lifetime = loadedDocument.Lifetime;
        var content = await provider.LoadSafely(request, lifetime);
        if (!lifetime.IsCancellationRequested)
        {
            var text = content is null
                ? null
                : StyleSheetDecoder.Decode(content.Data.Span, content.Encoding);
            loadedDocument.Styles.AddExternalSheet(request.ResolvedUri, text);
            loadedDocument.Invalidate();
            ScheduleUpdate();
        }
    }

    private async Task AddFont(LoadedDocument loadedDocument, ResourceProvider provider, ResourceRequest request)
    {
        var lifetime = loadedDocument.Lifetime;
        var content = await provider.LoadSafely(request, lifetime);
        if (lifetime.IsCancellationRequested)
        {
            return;
        }

        if (content is null)
        {
            loadedDocument.Fonts.AddFailure(request.ResolvedUri);
        }
        else
        {
            // The decompression of a large font needs a while.
            await Task.Run(() => loadedDocument.Fonts.Add(request.ResolvedUri, content.Data));
        }

        if (!lifetime.IsCancellationRequested)
        {
            loadedDocument.Invalidate();
            ScheduleUpdate();
        }
    }

    // Many files can arrive at nearly the same time, so a single layout serves all of them.
    private void ScheduleUpdate()
    {
        if (_isUpdatePending)
        {
            return;
        }

        _isUpdatePending = true;
        Host.Post(Update, PostPriority.Background);
    }

    private void Update()
    {
        _isUpdatePending = false;
        Host.RequestLayout();
        Host.RequestDrawing();
        if (_pendingFileCount == 0 && IsLoadingResources)
        {
            // With the last file, the message can need more of them, for example the images of a
            // style sheet.
            Host.UpdateLayout();
        }

        IsLoadingResources = _pendingFileCount > 0;
    }
}
