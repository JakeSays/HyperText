using HyperText.Dom;
using HyperText.Editing.Cleaning;
using HyperText.Layout.Geometry;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Editing.Tests.Cleaning;

// Lays out a message and runs the content cleaner.
internal static class CleanedMessage
{
    public const float UsualWidth = 800;

    public static string Clean(string markup, float width = UsualWidth, string? address = null)
    {
        return Create(markup, width, address).InnerHtml;
    }

    public static DocumentFragment Create(string markup, float width = UsualWidth, string? address = null, bool isDraft = false)
    {
        const float WindowHeight = 600;
        var cancellationToken = TestContext.Current.CancellationToken;
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(markup, cancellationToken).Document;
        if (address is not null)
        {
            document.Address = address;
        }

        var media = new MediaEnvironment(width, WindowHeight);
        using var renderer = new PageRenderer(document, new StyleEnvironment(media, fonts: PageRenderer.CreateMeasurer()));
        var size = new PhysicalSize(LayoutUnit.FromPixels(width), LayoutUnit.Zero);
        var page = renderer.Render(size, size, cancellationToken);
        return new ContentCleaner(renderer.Styles, page, renderer.Images.Selector, isDraft).CreateCopy(cancellationToken);
    }
}
