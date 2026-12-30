using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using SkiaSharp;
using Std.Html.Controls.Html;
using Std.Html.Painting.Display;
using Std.Html.Painting.Pages;
using Std.Html.Painting.Skia;
using Std.Html.Parsing;

namespace Std.Html.Controls.Printing;

/// <summary>
/// The pages of a document for printing. An application can write them to a PDF file, draw them, or show them in a
/// <see cref="PrintPreview" />. The pages never change, so every thread can use them.
/// </summary>
/// <remarks>
/// On Linux and macOS, an application can send the PDF file to the printer. On Windows, it can draw each page in the resolution of the printer
/// and print the picture.
/// </remarks>
public sealed class PaginatedDocument
{
    private const double UnitsPerInch = 96;
    private const int BytesPerPixel = 4;

    private readonly ImmutableArray<PrintedPage> _pages;

    /// <summary>The sizes of all pages in units of 1/96 inch. The document is empty if the preparation was canceled or lasted too long.</summary>
    public ImmutableArray<Size> PageSizes { get; }

    /// <summary>Whether something is missing, because the message exceeds one of the limits or because the preparation ended early.</summary>
    public LoadOutcome Outcome { get; }

    internal PaginatedDocument(ImmutableArray<PrintedPage> pages, LoadOutcome outcome)
    {
        _pages = pages;
        PageSizes = [.. pages.Select(static page => new Size(page.Size.Width.ToSingle(), page.Size.Height.ToSingle()))];
        Outcome = outcome;
    }

    /// <summary>
    /// Lays out the HTML text of a document in pages. An application can use this to print several messages from a list.
    /// </summary>
    /// <param name="document">The HTML text and its settings.</param>
    /// <param name="options">The paper and the like, or null for the default options.</param>
    /// <param name="cancellationToken">Cancels the preparation. The result is empty in this case.</param>
    /// <returns>The pages. The preparation happens in the background, and only the resource provider runs on the current thread.</returns>
    public static async Task<PaginatedDocument> Create(PrintableDocument document, PrintOptions? options = null, CancellationToken cancellationToken = default)
    {
        var address = HtmlControl.NormalizeAddress(document.Address);
        var result = await Task.Run(() => new HtmlParser(document.Limits.Parser).ParseDocument(document.Markup, cancellationToken));
        if (cancellationToken.IsCancellationRequested)
        {
            return new PaginatedDocument([], LoadOutcome.Canceled);
        }

        if (address is not null)
        {
            result.Document.Address = address;
        }

        using var printer = new DocumentPrinter(result.Document, result.Outcome is HtmlParseOutcome.Complete, document, options ?? new PrintOptions());
        return await printer.Run(cancellationToken);
    }

    /// <summary>Writes the pages as a PDF file. Its text can be searched and copied, and its links work.</summary>
    /// <param name="stream">The target. It stays open.</param>
    /// <param name="details">Information about the file, or null.</param>
    /// <param name="pages">The numbers of the pages in the order for the file, starting at 0, or null for all pages.</param>
    /// <param name="cancellationToken">Stops the work with an exception. The file is not complete in this case.</param>
    public void WritePdf(Stream stream, PdfDetails? details = null, ImmutableArray<int>? pages = null, CancellationToken cancellationToken = default)
    {
        var usedPages = pages is { } numbers
            ? [.. numbers.Select(number => _pages[number])]
            : _pages;
        PdfWriter.Write(stream, usedPages, details?.Title, details?.Author, details?.Subject, cancellationToken);
    }

    /// <summary>
    /// Draws a part of a page into memory, for example a strip for a printer. A whole page in the resolution of a printer can need more than 100
    /// megabytes.
    /// </summary>
    /// <param name="page">The number of the page, starting at 0.</param>
    /// <param name="area">The part of the page, in pixels of the resolution.</param>
    /// <param name="dotsPerInch">The resolution. With 96, a pixel has the size of a unit of Avalonia.</param>
    /// <param name="pixels">
    /// The address of the first pixel. Each pixel has four bytes: blue, green, red and alpha. Everything is opaque, because the paper is white.
    /// </param>
    /// <param name="rowBytes">The number of bytes from one row to the next one.</param>
    public void DrawPage(int page, PixelRect area, double dotsPerInch, nint pixels, int rowBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(dotsPerInch);
        ArgumentOutOfRangeException.ThrowIfLessThan(rowBytes, area.Width * BytesPerPixel);
        var list = _pages[page].DisplayList;
        var info = new SKImageInfo(area.Width, area.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info, pixels, rowBytes);
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);
        canvas.Translate(-area.X, -area.Y);
        canvas.Scale((float)(dotsPerInch / UnitsPerInch));
        SkiaPainter.DrawForPaper(canvas, list);
    }

    internal DisplayList GetDisplayList(int page)
    {
        return _pages[page].DisplayList;
    }
}
