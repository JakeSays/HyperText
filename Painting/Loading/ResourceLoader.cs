using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Painting.Fonts.Web;
using HyperText.Painting.Images;
using HyperText.Painting.Pages;
using HyperText.Style.Rules;

namespace HyperText.Painting.Loading;

// Requests the files of a page from the application, and adds them to the page. The controls do this step by step instead, because they display the page
// at the same time.
internal sealed class ResourceLoader
{
    private readonly PageRenderer _renderer;
    private readonly ResourceProvider _provider;

    // The addresses of style sheets that the application already knows about
    private readonly HashSet<string> _requestedSheets = new(StringComparer.Ordinal);

    public ResourceLoader(PageRenderer renderer, ResourceProvider provider)
    {
        _renderer = renderer;
        _provider = provider;
    }

    // Requests everything that the last layout was missing. The result tells whether there is something new, which can refer to further files.
    public async Task<bool> LoadMissingFiles(CancellationToken cancellationToken)
    {
        var images = _renderer.Images.DequeueRequests();
        var fonts = _renderer.Fonts.DequeueRequests();
        var sheets = _renderer.Styles.ExternalSheets.MissingAddresses.Where(_requestedSheets.Add).ToList();
        var pendingImages = images.Select(request => AddImage(request, cancellationToken)).ToList();
        var pendingFonts = fonts.Select(request => AddFont(request, cancellationToken)).ToList();
        var pendingSheets = sheets.Select(address => LoadStyleSheet(address, cancellationToken)).ToList();
        await Task.WhenAll(pendingImages);
        await Task.WhenAll(pendingFonts);
        for (var i = 0; i < sheets.Count; i++)
        {
            _renderer.Styles.AddExternalSheet(sheets[i], await pendingSheets[i]);
        }

        return images.Count + fonts.Count + sheets.Count > 0 && !cancellationToken.IsCancellationRequested;
    }

    private async Task AddFont(WebFontRequest font, CancellationToken cancellationToken)
    {
        var request = new ResourceRequest(ResourceKind.Font, font.Text, font.Address, null, null);
        if (await _provider.LoadSafely(request, cancellationToken) is { } content)
        {
            await Task.Run(() => _renderer.Fonts.Add(request.Address, content.Data));
        }
        else
        {
            _renderer.Fonts.AddFailure(request.Address);
        }
    }

    private async Task AddImage(ImageRequest image, CancellationToken cancellationToken)
    {
        var request = new ResourceRequest(ResourceKind.Image, image.Text, image.Address, image.Width, image.Height);
        var content = await _provider.LoadSafely(request, cancellationToken);
        if (content is null)
        {
            _renderer.Images.AddFailure(request.Address);
        }
        else if (content == ResourceContent.NotDownloaded)
        {
            _renderer.Images.Postpone(request.Address);
        }
        else
        {
            await Task.Run(() => _renderer.Images.Add(request.Address, content.Data));
        }
    }

    private async Task<string?> LoadStyleSheet(string address, CancellationToken cancellationToken)
    {
        var request = new ResourceRequest(ResourceKind.StyleSheet, address, address, null, null);
        return await _provider.LoadSafely(request, cancellationToken) is { } content
            ? StyleSheetDecoder.Decode(content.Data.Span, content.Charset)
            : null;
    }
}
