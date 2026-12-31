using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Layout.Loading;
using HyperText.Style.Images;

namespace HyperText.Layout;

/// <summary>
/// Everything that a <see cref="LayoutEngine" /> needs from the application. An application derives
/// a class from this one and overrides the methods for the features that it supports.
/// </summary>
/// <remarks>
/// <para>
/// The engine never loads anything itself, and it does not decode any pixels. If a method fails
/// with an exception, its default applies.
/// </para>
/// <para>
/// An application can use the same object for several documents. If these have different threads,
/// the methods run on all of these threads.
/// </para>
/// </remarks>
public abstract class LayoutEngineHost
{
    // The formats whose size the engine finds itself
    private static readonly ImageFormats KnownFormats = new(static () => true);

    /// <summary>
    /// Supplies a style sheet, an image or a font. The default is that the file is not available.
    /// </summary>
    /// <remarks>
    /// The owner of a server can see from each request that somebody is reading the document. Fonts
    /// are also read by native code in the process of the application, so it should only supply
    /// them if it trusts the author.
    /// </remarks>
    /// <param name="request">
    /// The file. Each URI appears only once for a document. If the file was not available, it
    /// appears again after a call of <see cref="LayoutEngine.ReloadResources" /> and after the
    /// cancellation of a layout.
    /// </param>
    /// <param name="cancellationToken">Cancels the request together with the layout.</param>
    /// <returns>
    /// The file, or null if it is not available. For an image that the application could download
    /// later, the result is <see cref="ResourceContent.NotDownloaded" />.
    /// </returns>
    protected internal virtual Task<ResourceContent?> LoadResource(ResourceRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult<ResourceContent?>(null);
    }

    /// <summary>
    /// Decides whether the application can draw images of a format. A document can contain the same
    /// image in several formats, for example in a <c>picture</c> element, and the first suitable
    /// one counts.
    /// </summary>
    /// <param name="mediaType">The name of the format, for example <c>image/avif</c>.</param>
    /// <returns>
    /// Whether the application supports the format. The default is true for JPEG, PNG, GIF, WebP,
    /// AVIF, BMP, ICO and SVG.
    /// </returns>
    protected internal virtual bool SupportsImageFormat(string mediaType)
    {
        return KnownFormats.Supports(mediaType);
    }

    /// <summary>
    /// Finds the size of an image if the engine does not know its format. The engine reads the size
    /// of JPEG, PNG, GIF, WebP, AVIF, BMP, ICO and SVG files itself.
    /// </summary>
    /// <param name="uri">The absolute URI of the image.</param>
    /// <param name="file">The bytes of the file.</param>
    /// <returns>
    /// The size of the upright image in pixels, or null if the file is not an image. The default is
    /// null.
    /// </returns>
    protected internal virtual Size? FindImageSize(string uri, ReadOnlyMemory<byte> file)
    {
        return null;
    }

    /// <summary>
    /// Finds the visible parts of an image, so that text can flow around them. Only the property
    /// <c>shape-outside</c> with an image needs this.
    /// </summary>
    /// <param name="uri">
    /// The absolute URI of the image. The text after a number sign can select a part of an SVG
    /// file.
    /// </param>
    /// <param name="file">The bytes of the file.</param>
    /// <param name="size">
    /// The size that the image has in the layout, in pixels of the screen. The application scales
    /// the image to this size.
    /// </param>
    /// <returns>
    /// The opacity of each pixel from 0 to 255, row by row from the top, or null if it is not
    /// known. The default is null, and the text then flows around the margin of the whole box.
    /// </returns>
    protected internal virtual byte[]? DecodeAlpha(string uri, ReadOnlyMemory<byte> file, Size size)
    {
        return null;
    }

    // The code of the application can fail for many reasons, for example if the network is missing.
    // The document then lacks the file. Only images have a placeholder, so all other files are
    // either there or missing.
    internal async Task<ResourceContent?> LoadSafely(ResourceRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var content = await LoadResource(request, cancellationToken);
            return content == ResourceContent.NotDownloaded && request.Kind is not ResourceKind.Image
                ? null
                : content;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return null;
        }
    }

    internal bool SupportsSafely(string mediaType)
    {
        try
        {
            return SupportsImageFormat(mediaType);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return KnownFormats.Supports(mediaType);
        }
    }

    // The result is null if the size is not possible.
    internal Size? FindSizeSafely(string uri, ReadOnlyMemory<byte> file)
    {
        try
        {
            return FindImageSize(uri, file) is { Width: > 0, Height: > 0 } size
                ? size
                : null;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return null;
        }
    }

    // The result is null if the number of pixels is wrong.
    internal byte[]? DecodeSafely(string uri, ReadOnlyMemory<byte> file, Size size)
    {
        try
        {
            return DecodeAlpha(uri, file, size) is { } pixels && pixels.LongLength == (long)size.Width * size.Height
                ? pixels
                : null;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return null;
        }
    }
}
