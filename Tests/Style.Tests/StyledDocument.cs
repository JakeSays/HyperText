using System;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Parsing;
using HyperText.Style.Environment;
using HyperText.Style.Selectors;
using HyperText.Style.Values;
using Xunit;

namespace HyperText.Style.Tests;

// A document with its style engine.
internal sealed class StyledDocument : IDisposable
{
    private const string Uri = "https://example.com/page.html";

    public Document Document { get; }

    public StyleEngine Engine { get; }

    // The seconds since the start of the page, if animations run in the document
    public double Time { get; private set; }

    public StyledDocument(string html, StyleOptions? options = null, StyleEnvironment? environment = null, bool playsAnimations = false)
    {
        Document = new HtmlParser(new HtmlParserOptions()).ParseDocument(html, default).Document;
        Document.Uri = Uri;
        Engine = new StyleEngine(Document, environment ?? new StyleEnvironment(), options);
        if (playsAnimations)
        {
            Engine.ChangeClock(() => Time, null);
        }

        Update();
    }

    public void Dispose()
    {
        Engine.Dispose();
    }

    public Element Find(string id)
    {
        return Document.FindElementById(id) ?? throw new ArgumentException($"The document does not contain the ID '{id}'.", nameof(id));
    }

    public string GetValue(string id, string property)
    {
        return GetValue(Find(id), property);
    }

    public string GetValue(Element element, string property)
    {
        return GetText(Engine.GetStyle(element).Style, property);
    }

    public string? FindPartValue(string id, CssPseudoElement part, string property)
    {
        return Engine.GetStyle(Find(id)).FindPseudoElement(part) is { } style
            ? GetText(style, property)
            : null;
    }

    // The same for a part of a form field
    public string? FindPartValue(string id, string part, string property)
    {
        return Engine.GetStyle(Find(id)).FindInnerElement(part) is { } style
            ? GetText(style, property)
            : null;
    }

    public PointerTarget CreateTarget(string id, params ImmutableArray<string> parts)
    {
        return new PointerTarget(Find(id), parts, false);
    }

    public StyleChange Update()
    {
        return Engine.Update(TestContext.Current.CancellationToken);
    }

    // Updates the styles for another time of the animations.
    public StyleChange MoveTo(double time)
    {
        Time = time;
        return Update();
    }

    private static string GetText(ComputedStyle style, string property)
    {
        var id = CssProperties.Find(property) ?? throw new ArgumentException($"The property '{property}' does not exist.", nameof(property));
        return style.GetResolvedValue(id).ToString();
    }
}
