using System;
using HyperText.Dom;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class HtmlMarkupTests
{
    private const string Unsafe = "<b onclick=\"1\">a</b><script>1</script>";
    private const string Safe = "<b>a</b>";

    private readonly Document _document = new();
    private readonly Element _root;

    public HtmlMarkupTests()
    {
        _root = _document.CreateElement("div");
        _root.InnerHtml = "<p>1</p><i>2</i>";
    }

    [Fact]
    public void TheContextDecidesHowMarkupIsRead()
    {
        var table = _document.CreateElement("table");
        table.InnerHtml = "<tr><td>a";
        Assert.Equal("<tbody><tr><td>a</td></tr></tbody>", table.InnerHtml);
        _root.InnerHtml = "<tr><td>a";
        Assert.Equal("a", _root.InnerHtml);

        var other = _document.CreateElementWithNamespace("urn:x", "a");
        other.InnerHtml = "<o:c/>d";
        Assert.Equal("urn:x", other.FirstElementChild!.Name.NamespaceAddress);
        Assert.Equal("d", other.LastChild!.TextContent);
    }

    [Fact]
    public void TheContentOfATemplateIsReplaced()
    {
        var template = (TemplateElement)_document.CreateElement("template");
        template.InnerHtml = "<p>a</p>";
        Assert.False(template.HasChildren);
        Assert.Equal("<p>a</p>", template.InnerHtml);
        template.AppendHtml("b");
        template.PrependHtml("c");
        Assert.Equal("c<p>a</p>b", template.Contents.InnerHtml);
        template.Contents.FirstElementChild!.AfterHtml("d");
        Assert.Equal("c<p>a</p>db", template.InnerHtml);

        template.Append(_document.CreateElement("u"));
        CheckError(DomErrorKind.HierarchyRequest, () => template.FirstChild!.BeforeHtml("e"));
    }

    [Fact]
    public void AnElementIsReplacedByMarkup()
    {
        _root.FirstElementChild!.OuterHtml = "a<u>b</u>";
        Assert.Equal("a<u>b</u><i>2</i>", _root.InnerHtml);
        _root.OuterHtml = "ignored";
        Assert.Equal("a<u>b</u><i>2</i>", _root.InnerHtml);

        _document.AppendChild(_document.CreateElement("html"));
        CheckError(DomErrorKind.NoModificationAllowed, () => _document.DocumentElement!.OuterHtml = "a");
    }

    [Fact]
    public void MarkupIsInsertedAtTheEdges()
    {
        var paragraph = _root.FirstElementChild!;
        paragraph.InsertAdjacentHtml(AdjacentPosition.BeforeBegin, "<b>a</b>");
        paragraph.InsertAdjacentHtml(AdjacentPosition.AfterBegin, "<b>b</b>");
        paragraph.InsertAdjacentHtml(AdjacentPosition.BeforeEnd, "<b>c</b>");
        paragraph.InsertAdjacentHtml(AdjacentPosition.AfterEnd, "<b>d</b>");
        Assert.Equal("<b>a</b><p><b>b</b>1<b>c</b></p><b>d</b><i>2</i>", _root.InnerHtml);
        CheckError(DomErrorKind.NoModificationAllowed, () => _root.InsertAdjacentHtml(AdjacentPosition.BeforeBegin, "a"));

        // Inside of html, the markup is read as if it were in the body.
        var html = _document.AppendChild(_document.CreateElement("html"));
        html.InsertAdjacentHtml(AdjacentPosition.BeforeEnd, "<p>a");
        Assert.Equal("<p>a</p>", html.InnerHtml);
        CheckError(DomErrorKind.NoModificationAllowed, () => html.InsertAdjacentHtml(AdjacentPosition.AfterEnd, "a"));
    }

    [Fact]
    public void SafeMethodsRemoveScripts()
    {
        _root.SetHtml(Unsafe);
        Assert.Equal(Safe, _root.InnerHtml);
        _root.SetHtmlUnsafe(Unsafe);
        Assert.Equal(Unsafe, _root.InnerHtml);
        _root.ReplaceChildren(_document.CreateElement("hr"));
        _root.AppendHtml(Unsafe);
        _root.PrependHtmlUnsafe(Unsafe);
        Assert.Equal($"{Unsafe}<hr>{Safe}", _root.InnerHtml);

        _root.ReplaceChildren(_document.CreateElement("hr"));
        var line = _root.FirstElementChild!;
        line.BeforeHtml(Unsafe);
        line.AfterHtmlUnsafe(Unsafe);
        Assert.Equal($"{Safe}<hr>{Unsafe}", _root.InnerHtml);
        line.ReplaceWithHtml("<u onclick=1>c</u>");
        Assert.Equal($"{Safe}<u>c</u>{Unsafe}", _root.InnerHtml);
        _root.ReplaceChildren("d");
        _root.FirstChild!.ReplaceWithHtmlUnsafe(Unsafe);
        Assert.Equal(Unsafe, _root.InnerHtml);
    }

    [Fact]
    public void ASanitizerCannotAllowScripts()
    {
        var sanitizer = new HtmlSanitizer();
        sanitizer.AllowElement(ElementName.Create(MarkupNamespace.Html, "script"));
        _root.SetHtml(Unsafe, sanitizer);
        Assert.Equal(Safe, _root.InnerHtml);
        sanitizer.RemoveElement(ElementName.Create(MarkupNamespace.Html, "b"));
        _root.SetHtml("<b>a</b><i>c</i>", sanitizer);
        Assert.Equal("<i>c</i>", _root.InnerHtml);
    }

    [Fact]
    public void SafeMethodsDoNotChangeAScript()
    {
        var script = _document.CreateElement("script");
        script.Append("1");
        script.SetHtml("2");
        script.AppendHtml("2");
        script.FirstChild!.ReplaceWithHtml("2");
        Assert.Equal("1", script.TextContent);
        script.SetHtmlUnsafe("3");
        Assert.Equal("3", script.TextContent);
    }

    [Fact]
    public void ANodeAloneHasNoNeighbors()
    {
        Assert.Equal(HtmlParseOutcome.Complete, _root.BeforeHtml("a"));
        Assert.Equal(HtmlParseOutcome.Complete, _root.AfterHtmlUnsafe("a"));
        Assert.Equal(HtmlParseOutcome.Complete, _root.ReplaceWithHtml("a"));
        Assert.Null(_root.Parent);
    }

    [Fact]
    public void DocumentsAndTheirRootAreProtected()
    {
        var html = _document.AppendChild(_document.CreateElement("html"));
        CheckError(DomErrorKind.HierarchyRequest, () => _document.SetHtml("a"));
        CheckError(DomErrorKind.HierarchyRequest, () => _document.AppendHtml("a"));
        CheckError(DomErrorKind.HierarchyRequest, () => html.AppendHtml("a"));
        CheckError(DomErrorKind.HierarchyRequest, () => html.AfterHtml("a"));
        html.SetHtml("a");
        Assert.Equal("<head></head><body>a</body>", html.InnerHtml);
        CheckError(DomErrorKind.HierarchyRequest, () => html.FirstChild!.ReplaceWithHtml("a"));
    }

    [Fact]
    public void AShadowRootUsesItsElementAsTheContext()
    {
        _root.SetHtmlUnsafe("<div><template shadowrootmode=open>a</template></div>");
        var shadowRoot = _root.FirstElementChild!.ShadowRoot!;
        shadowRoot.AppendHtml("<b>b</b>");
        Assert.Equal("a<b>b</b>", shadowRoot.InnerHtml);
        shadowRoot.InnerHtml = "<i>c";
        Assert.Equal("<i>c</i>", shadowRoot.InnerHtml);
        shadowRoot.FirstElementChild!.OuterHtml = "d";
        Assert.Equal("d", shadowRoot.InnerHtml);

        // The property ignores declarative shadow roots, and SetHtmlUnsafe does not.
        _root.InnerHtml = "<div><template shadowrootmode=open>a</template></div>";
        Assert.Null(_root.FirstElementChild!.ShadowRoot);
    }

    [Fact]
    public void ARangeCreatesNodesForItsPlace()
    {
        var table = _document.CreateElement("table");
        using var range = _document.CreateRange();
        range.SelectContents(table);
        Assert.Equal("<tbody><tr></tr></tbody>", range.CreateFragment("<tr>").InnerHtml);
        range.SelectContents(_root.FirstChild!.FirstChild!);
        Assert.Equal("<b>a</b>", range.CreateFragment("<b>a").InnerHtml);
        Assert.Equal("<p>1</p><i>2</i>", _root.InnerHtml);
    }

    [Fact]
    public void ALimitIsReported()
    {
        var options = new HtmlParserOptions(3, 100);
        Assert.Equal(HtmlParseOutcome.NodeLimitReached, _root.SetHtmlUnsafe("<a></a><b></b><i></i><u></u>", options));
    }

    private static void CheckError(DomErrorKind expected, Action action)
    {
        Assert.Equal(expected, Assert.Throws<DomException>(action).Kind);
    }
}
