using System;
using System.Threading;
using HyperText.Dom;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Fuzzer.Tests;

public sealed class TreeValidatorTests
{
    private readonly Document _document;
    private readonly Element _body;

    private Node FirstChild => _body.FirstChild ?? throw new InvalidOperationException("The body has children.");

    public TreeValidatorTests()
    {
        var parser = new HtmlParser(new HtmlParserOptions());
        _document = parser.ParseDocument("<p>a</p><p>b</p><template><i>c</i></template>", CancellationToken.None).Document;
        _body = _document.Body ?? throw new InvalidOperationException("The parser always creates a body.");
    }

    [Fact]
    public void AParsedDocumentIsValid()
    {
        var validator = new TreeValidator(null);
        Assert.Null(validator.FindProblem(_document));

        // The document, html, head, body, two paragraphs with text, the template, its contents, and
        // i with text.
        Assert.Equal(12, validator.NodeCount);
        Assert.Equal(3, validator.MaximumDepth);
    }

    [Fact]
    public void AWrongParentIsFound()
    {
        FirstChild.Parent = _document;
        CheckProblem("another parent");
    }

    [Fact]
    public void AWrongPreviousSiblingIsFound()
    {
        FirstChild.PreviousSibling = _body.LastChild;
        CheckProblem("another previous sibling");
    }

    [Fact]
    public void ALoopIsFound()
    {
        var lastChild = _body.LastChild ?? throw new InvalidOperationException("The body has children.");
        lastChild.NextSibling = FirstChild;
        CheckProblem("occurs twice");
    }

    [Fact]
    public void AWrongLastChildIsFound()
    {
        FirstChild.NextSibling = null;
        CheckProblem("last child");
    }

    private void CheckProblem(string expected)
    {
        var problem = new TreeValidator(null).FindProblem(_document);
        Assert.Contains(expected, problem);
    }
}
