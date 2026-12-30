using System.Collections.Immutable;
using System.IO;
using System.Threading;
using HyperText.Painting.Pages;
using SkiaSharp;

namespace HyperText.Painting.Skia;

// Creates PDF files.
internal static class PdfWriter
{
    // A point is the usual unit of PDF files, with 72 for an inch.
    private const float PointsPerPixel = 72f / 96;

    // Effects become pictures with this resolution, as in Chrome.
    private const float DotsPerInch = 300;

    // The stream stays open.
    public static void Write(
        Stream stream,
        ImmutableArray<PrintedPage> pages,
        string? title = null,
        string? author = null,
        string? subject = null,
        CancellationToken cancellationToken = default)
    {
        var metadata = new SKDocumentPdfMetadata(DotsPerInch)
        {
            Title = title,
            Author = author,
            Subject = subject,
        };
        using var fonts = PdfFonts.Create(pages);
        using var document = SKDocument.CreatePdf(stream, metadata);
        foreach (var page in pages)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                document.Abort();
                cancellationToken.ThrowIfCancellationRequested();
            }

            using var canvas = document.BeginPage(page.Size.Width.ToSingle() * PointsPerPixel, page.Size.Height.ToSingle() * PointsPerPixel);
            canvas.Scale(PointsPerPixel);
            SkiaPainter.DrawForPaper(canvas, page.DisplayList, fonts);
            foreach (var target in page.LinkTargets)
            {
                using var name = canvas.DrawNamedDestinationAnnotation(target.Point.ToSkia(), target.Name);
            }

            document.EndPage();
        }

        document.Close();
    }
}
