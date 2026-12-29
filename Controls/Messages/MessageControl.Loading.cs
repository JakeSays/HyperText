using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Threading;
using Std.Html.Controls.Resources;
using Std.Html.Dom.Addresses;
using Std.Html.Parsing;
using Std.Html.Style.Rules;

namespace Std.Html.Controls.Messages;

// Loading messages, and the files that they refer to
public abstract partial class MessageControl
{
    // The addresses of style sheets that the host already knows about
    private readonly HashSet<string> _requestedSheets = new(StringComparer.Ordinal);

    // The preparation of the next message, while it runs
    private CancellationTokenSource? _preparation;

    // The settings of the last layout. The next message is prepared for the same ones.
    private PageSettings? _settings;

    // How many files of the current message the host still has to deliver
    private int _pendingFileCount;

    private bool _isUpdatePending;
    private bool _isLoadingResources;

    /// <summary>Defines the property <see cref="IsLoadingResources" />.</summary>
    public static readonly DirectProperty<MessageControl, bool> IsLoadingResourcesProperty =
        AvaloniaProperty.RegisterDirect<MessageControl, bool>(nameof(IsLoadingResources), control => control.IsLoadingResources);

    /// <summary>Defines the property <see cref="ShowImagePlaceholders" />.</summary>
    public static readonly StyledProperty<bool> ShowImagePlaceholdersProperty =
        AvaloniaProperty.Register<MessageControl, bool>(nameof(ShowImagePlaceholders), true);

    /// <summary>
    /// Whether an image that the host has not downloaded appears as a frame with a small picture and the alternative text. If the message
    /// defines the size of the image, the frame already has it, so the text does not move when the image arrives. Otherwise, such an image looks
    /// broken. The default is true.
    /// </summary>
    /// <remarks>
    /// This applies to the images for which the host returns <see cref="ResourceContent.NotDownloaded" />, and to all missing images if there is no
    /// <see cref="ResourceProvider" />.
    /// </remarks>
    public bool ShowImagePlaceholders
    {
        get => GetValue(ShowImagePlaceholdersProperty);
        set => SetValue(ShowImagePlaceholdersProperty, value);
    }

    /// <summary>
    /// Whether the message still waits for images, style sheets or fonts from the <see cref="ResourceProvider" />. This starts with each new
    /// message, and ends when all files are visible or not available. A host can wait for this before it displays the control.
    /// </summary>
    public bool IsLoadingResources
    {
        get => _isLoadingResources;
        private set => SetAndRaise(IsLoadingResourcesProperty, ref _isLoadingResources, value);
    }

    /// <summary>
    /// Requests all files again that were not available. A host calls this after the user has allowed remote images.
    /// </summary>
    public void ReloadResources()
    {
        if (_message is null)
        {
            return;
        }

        _requestedSheets.Clear();
        _message.Images.ForgetFailures();
        _message.Images.IsBlocking = ResourceProvider is null;
        _message.Fonts.IsBlocking = ResourceProvider is null;
        _message.Fonts.ForgetFailures();
        _message.Invalidate();
        ScheduleUpdate();
    }

    // Removes the current message, and stops the preparation of another one.
    private protected void RemoveMessage()
    {
        _preparation?.Cancel();
        _preparation = null;
        Show(null);
    }

    // An absolute address in its usual form
    internal static string? NormalizeAddress(string? address)
    {
        return address is null
            ? null
            : WebAddress.Parse(address)?.Href ?? throw new ArgumentException($"'{address}' is not an absolute address.", nameof(address));
    }

    // Displays a message. The caller supplies its text, and everything else happens in the background.
    private protected async Task<LoadOutcome> LoadMessage(Func<CancellationToken, Task<MessageSource>> createSource, string? address)
    {
        // The setting has to be valid before anything starts.
        var baseAddress = NormalizeAddress(address);
        var limits = Limits;
        var settings = _settings ?? CreateSettings(Bounds.Width);
        var isBlocking = ResourceProvider is null;
        _preparation?.Cancel();
        var preparation = new CancellationTokenSource(limits.MaximumLoadTime);
        _preparation = preparation;
        Message? message = null;
        var isSourceComplete = true;
        try
        {
            var source = await createSource(preparation.Token);
            isSourceComplete = source.IsComplete;
            message = await Task.Run(() => Prepare(source, baseAddress, settings, limits, isBlocking, preparation.Token));
        }
        catch (OperationCanceledException) when (preparation.IsCancellationRequested)
        {
            // The message is empty in this case, and the reason decides about the rest.
        }

        var isCurrent = _preparation == preparation;
        preparation.Dispose();
        if (!isCurrent)
        {
            message?.Dispose();
            return LoadOutcome.Canceled;
        }

        _preparation = null;
        Show(message);
        return message switch
        {
            null => LoadOutcome.TimedOut,
            { ParseOutcome: HtmlParseOutcome.Complete } when isSourceComplete => LoadOutcome.Complete,
            _ => LoadOutcome.Incomplete,
        };
    }

    // Runs in the background, so nothing in here can use the control.
    private protected static Message Prepare(
        MessageSource source,
        string? baseAddress,
        PageSettings settings,
        MessageLimits limits,
        bool isBlocking,
        CancellationToken cancellationToken)
    {
        var result = new HtmlParser(limits.Parser).ParseDocument(source.Markup, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        if (baseAddress is not null)
        {
            result.Document.Address = baseAddress;
        }

        // The addresses of links and the order of Hebrew letters can depend on it.
        if (source.Encoding is { } encoding)
        {
            result.Document.Encoding = encoding;
        }

        var message = new Message(result, settings, limits);
        message.Images.IsBlocking = isBlocking;
        message.Fonts.IsBlocking = isBlocking;
        foreach (var image in source.Images)
        {
            message.AddImage(image);
        }

        message.Render(settings, cancellationToken);
        return message;
    }

    private void Show(Message? message)
    {
        EndDrag();
        StopMovements();
        _pressedAnimation = null;
        _animations.ChangeImages(message?.Images);
        _message?.Dispose();
        _message = message;
        _hoveredTarget = null;
        _pressedPart = null;
        _activeTarget = null;
        _scrollAnchor = null;
        _requestedSheets.Clear();
        _pendingFileCount = 0;
        IsLoadingResources = message is not null;
        OnMessageChanged();
        Peer?.ScheduleUpdate();
        ClearHover();
        ClearSearch();
        ReportSelection();
        InvalidateMeasure();
        InvalidateVisual();
        ScheduleUpdate();
    }

    // The control displays another message or none from now on.
    private protected virtual void OnMessageChanged()
    {
    }

    // The document has changed, and the page follows with the next layout.
    private protected void UpdatePage()
    {
        _message?.ApplyChanges();
        InvalidateMeasure();
        InvalidateVisual();
    }

    // Requests everything from the host that the last layout was missing.
    private void RequestFiles(Message message)
    {
        if (ResourceProvider is not { } provider)
        {
            return;
        }

        foreach (var request in message.Images.TakeRequests())
        {
            var imageRequest = new ResourceRequest(ResourceKind.Image, request.Text, request.Address, request.Width, request.Height);
            _ = AddFile(message, AddImage(message, provider, imageRequest));
        }

        foreach (var address in message.Styles.ExternalSheets.MissingAddresses)
        {
            if (_requestedSheets.Add(address))
            {
                var sheetRequest = new ResourceRequest(ResourceKind.StyleSheet, address, address, null, null);
                _ = AddFile(message, AddStyleSheet(message, provider, sheetRequest));
            }
        }

        foreach (var request in message.Fonts.TakeRequests())
        {
            var fontRequest = new ResourceRequest(ResourceKind.Font, request.Text, request.Address, null, null);
            _ = AddFile(message, AddFont(message, provider, fontRequest));
        }
    }

    // Counts a file until it has arrived.
    private async Task AddFile(Message message, Task loading)
    {
        if (loading.IsCompletedSuccessfully)
        {
            return;
        }

        _pendingFileCount++;
        ScheduleUpdate();
        await loading;
        if (_message == message)
        {
            _pendingFileCount--;
            ScheduleUpdate();
        }
    }

    private async Task AddImage(Message message, ResourceProvider provider, ResourceRequest request)
    {
        var lifetime = message.Lifetime;
        var content = await LoadFile(provider, request, lifetime);
        if (lifetime.IsCancellationRequested)
        {
            return;
        }

        if (content is null)
        {
            message.Images.AddFailure(request.Address);
        }
        else if (content == ResourceContent.NotDownloaded)
        {
            message.Images.Postpone(request.Address);
        }
        else
        {
            // Large images need a while, so this happens in the background as well.
            await Task.Run(() => message.Images.Add(request.Address, content.Data));
        }

        if (!lifetime.IsCancellationRequested)
        {
            message.Invalidate();
            ScheduleUpdate();
        }
    }

    private async Task AddStyleSheet(Message message, ResourceProvider provider, ResourceRequest request)
    {
        var lifetime = message.Lifetime;
        var content = await LoadFile(provider, request, lifetime);
        if (!lifetime.IsCancellationRequested)
        {
            var text = content is null
                ? null
                : StyleSheetDecoder.Decode(content.Data.Span, content.Charset);
            message.Styles.AddExternalSheet(request.Address, text);
            message.Invalidate();
            ScheduleUpdate();
        }
    }

    private async Task AddFont(Message message, ResourceProvider provider, ResourceRequest request)
    {
        var lifetime = message.Lifetime;
        var content = await LoadFile(provider, request, lifetime);
        if (lifetime.IsCancellationRequested)
        {
            return;
        }

        if (content is null)
        {
            message.Fonts.AddFailure(request.Address);
        }
        else
        {
            // The decompression of a large font needs a while.
            await Task.Run(() => message.Fonts.Add(request.Address, content.Data));
        }

        if (!lifetime.IsCancellationRequested)
        {
            message.Invalidate();
            ScheduleUpdate();
        }
    }

    // The code of the host can fail for many reasons, for example if the network is missing. The message then lacks the file. Only images have a
    // placeholder, so all other files are either there or missing.
    internal static async Task<ResourceContent?> LoadFile(ResourceProvider provider, ResourceRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var content = await provider.Load(request, cancellationToken);
            return content == ResourceContent.NotDownloaded && request.Kind is not ResourceKind.Image
                ? null
                : content;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return null;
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
        Dispatcher.UIThread.Post(Update, DispatcherPriority.Background);
    }

    private void Update()
    {
        _isUpdatePending = false;
        InvalidateMeasure();
        InvalidateVisual();
        if (_pendingFileCount == 0 && IsLoadingResources)
        {
            // With the last file, the message can need more of them, for example the images of a style sheet.
            UpdateLayout();
        }

        IsLoadingResources = _pendingFileCount > 0;
    }
}
