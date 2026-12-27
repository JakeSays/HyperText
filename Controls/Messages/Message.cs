using System;
using System.Collections.Generic;
using System.Threading;
using Std.Html.Dom;
using Std.Html.Editing.Images;
using Std.Html.Layout.Boxes;
using Std.Html.Painting.Images;
using Std.Html.Painting.Pages;
using Std.Html.Parsing;
using Std.Html.Style;
using Std.Html.Style.Environment;

namespace Std.Html.Controls.Messages;

// A loaded message: the document, its styles and images, and the rendered page. The control creates a new instance for each message that it
// loads, and disposes the previous one.
internal sealed class Message : IDisposable
{
    // Cancels the requests for images and style sheets that are still running when the message is disposed.
    private readonly CancellationTokenSource _lifetime = new();
    private readonly PageRenderer _renderer;

    // The pictures that the editor added. They stay even if the text does not refer to them anymore, because the user can undo that.
    private readonly List<EmbeddedImage> _embeddedImages = [];
    private FontMeasurer _measurer;
    private PageSettings _settings;
    private bool _isUpToDate;

    public Document Document { get; }

    public HtmlParseOutcome ParseOutcome { get; }

    public RenderedPage? Page { get; private set; }

    public ImageStore Images => _renderer.Images;

    public StyleEngine Styles => _renderer.Styles;

    public CancellationToken Lifetime => _lifetime.Token;

    public Message(HtmlDocumentParseResult result, PageSettings settings, MessageLimits limits)
    {
        Document = result.Document;
        ParseOutcome = result.Outcome;
        _settings = settings;
        _measurer = PageRenderer.CreateMeasurer(settings.Fonts, settings.FontRendering);
        _renderer = new PageRenderer(
            Document,
            settings.CreateEnvironment(_measurer),
            settings.Fonts,
            settings.FontRendering,
            limits.CreateRenderingLimits())
        {
            DarkPalette = settings.DarkPalette,
        };
        Styles.ChangeUserSheet(settings.StyleSheet);
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        _renderer.Dispose();
    }

    // Adds a picture that the text will refer to. Large files need a while, so this can happen in the background. The result is null if
    // the file does not contain a picture that we can display.
    public ReplacedContent? AddImage(EmbeddedImage image)
    {
        if (Images.Add(image.Address, image.Data) is not { } content)
        {
            return null;
        }

        lock (_embeddedImages)
        {
            _embeddedImages.Add(image);
        }

        return content;
    }

    public EmbeddedImage[] GetEmbeddedImages()
    {
        lock (_embeddedImages)
        {
            return [.. _embeddedImages];
        }
    }

    // Whether the page already shows the current state for these settings.
    public bool IsUpToDate(PageSettings settings)
    {
        return Page is not null && _isUpToDate && settings.Equals(_settings);
    }

    // Lays out the message for the settings, unless this is done already.
    public RenderedPage Render(PageSettings settings, CancellationToken cancellationToken = default)
    {
        if (!settings.Equals(_settings))
        {
            if (!settings.Fonts.Equals(_settings.Fonts) || !settings.FontRendering.Equals(_settings.FontRendering))
            {
                _measurer = PageRenderer.CreateMeasurer(settings.Fonts, settings.FontRendering);
            }

            if (settings.StyleSheet != _settings.StyleSheet)
            {
                Styles.ChangeUserSheet(settings.StyleSheet);
            }

            _settings = settings;
            _renderer.DarkPalette = settings.DarkPalette;
            _renderer.ChangeEnvironment(settings.CreateEnvironment(_measurer), settings.Fonts, settings.FontRendering);
            _isUpToDate = false;
        }

        if (Page is null || !_isUpToDate)
        {
            Page = _renderer.Render(settings.LayoutSize, settings.PaintSize, cancellationToken);
            _isUpToDate = true;
        }

        return Page;
    }

    // The next layout uses the files that have arrived.
    public void Invalidate()
    {
        _renderer.InvalidateBoxes();
        _isUpToDate = false;
    }

    // The next layout displays the changes of the document.
    public void ApplyChanges()
    {
        _isUpToDate = false;
    }
}
