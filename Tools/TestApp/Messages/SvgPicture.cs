using System;
using System.Net;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.Svg;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style.Environment;

namespace HyperText.TestApp.Messages;

// An SVG file from the disk. The viewer only displays HTML, so the file becomes an image in an
// empty page.
internal sealed class SvgPicture
{
    private const string ContentType = "image/svg+xml";

    // The elements of the file with their computed styles, up to the first error
    public Document Document { get; }

    // Why the viewer cannot display the file, or null
    public string? Error { get; }

    private SvgPicture(Document document, string? error)
    {
        Document = document;
        Error = error;
    }

    public static SvgPicture Read(string source, XmlParserOptions limits)
    {
        var result = Parse(source, limits, CancellationToken.None);
        var environment = new StyleEnvironment(new MediaEnvironment(), fonts: PageRenderer.CreateMeasurer());
        using var renderer = new PageRenderer(result.Document, environment);
        renderer.Styles.Update(CancellationToken.None);
        return new SvgPicture(result.Document, FindError(result));
    }

    public static XmlDocumentParseResult Parse(string source, XmlParserOptions limits, CancellationToken cancellationToken)
    {
        return new XmlParser(limits).ParseDocument(source, ContentType, cancellationToken);
    }

    // As in Chrome, the image is in the upper left corner, and fits into the window if its own
    // height is not fixed.
    public string CreatePage(string uri, string fileName)
    {
        var source = WebUtility.HtmlEncode(uri);
        var text = WebUtility.HtmlEncode(fileName);
        var style = HasFixedHeight()
            ? "display: block"
            : "display: block; max-height: 100vh";
        return $"<!DOCTYPE html><html><body style=\"margin: 0\"><img src=\"{source}\" alt=\"{text}\" style=\"{style}\"></body></html>";
    }

    private bool HasFixedHeight()
    {
        return Document.DocumentElement?.GetAttribute("height") is { } height && !height.Contains('%');
    }

    private static string? FindError(XmlDocumentParseResult result)
    {
        if (result.Error is { } error)
        {
            return error.ToString();
        }

        return result.Outcome switch
        {
            XmlParseOutcome.Complete => result.Document.DocumentElement is SvgRootElement
                ? null
                : "The first element is not \"svg\" in the namespace of SVG.",
            XmlParseOutcome.NodeLimitReached => "The file has more nodes than the settings allow.",
            XmlParseOutcome.EntityLimitReached => "The entities in the file are longer than the settings allow.",
            _ => throw new InvalidOperationException($"The outcome {result.Outcome} is not possible here."),
        };
    }
}
