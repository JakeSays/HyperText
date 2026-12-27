using System;
using Std.Html.Css;
using Std.Html.Css.Selectors;
using Std.Html.Dom;
using Std.Html.Parsing;
using Std.Html.Style.Environment;
using Std.Html.Style.Values;
using Xunit;

namespace Std.Html.Style.Tests;

// A document with its style engine.
internal sealed class StyledDocument : IDisposable
{
    private const string Address = "https://example.com/page.html";

    public Document Document { get; }

    public StyleEngine Engine { get; }

    public StyledDocument(string html, StyleOptions? options = null, StyleEnvironment? environment = null)
    {
        Document = new HtmlParser(new HtmlParserOptions()).ParseDocument(html, default).Document;
        Document.Address = Address;
        Engine = new StyleEngine(Document, environment ?? new StyleEnvironment(), options);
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
        return GetText(Engine.GetStyle(Find(id)).Style, property);
    }

    public string? FindPartValue(string id, CssPseudoElement part, string property)
    {
        return Engine.GetStyle(Find(id)).FindPseudoElement(part) is { } style
            ? GetText(style, property)
            : null;
    }

    public StyleChange Update()
    {
        return Engine.Update(TestContext.Current.CancellationToken);
    }

    private static string GetText(ComputedStyle style, string property)
    {
        var id = CssProperties.Find(property) ?? throw new ArgumentException($"The property '{property}' does not exist.", nameof(property));
        return style.GetResolvedValue(id).ToString();
    }
}
