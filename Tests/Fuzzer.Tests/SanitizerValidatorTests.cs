using System.Threading;
using HyperText.Dom;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Fuzzer.Tests;

public sealed class SanitizerValidatorTests
{
    // The parser keeps everything here, so the default rules find the part that is not allowed.
    [Theory]
    [InlineData("<b>a</b><a href=b>c</a>", null)]
    [InlineData("<!--a-->", null)]
    [InlineData("<p><!--a-->", "a comment")]
    [InlineData("<p><?a b?>", "instruction 'a'")]
    [InlineData("<video>", "element 'video'")]
    [InlineData("<p class=a>", "attribute 'class' of 'p'")]
    [InlineData("<p data-a=b>", "attribute 'data-a' of 'p'")]
    [InlineData("<a href=' JAVA&#10;script:a'>b</a>", "a script")]
    public void WhatTheRulesExcludeIsFound(string markup, string? expected)
    {
        var parser = new HtmlParser(new HtmlParserOptions());
        var document = parser.ParseDocument(markup, CancellationToken.None).Document;
        var validator = new TreeValidator(new SanitizerValidator(new HtmlSanitizer().GetConfiguration()));
        var problem = validator.FindProblem(document);
        if (expected is null)
        {
            Assert.Null(problem);
        }
        else
        {
            Assert.Contains(expected, problem);
        }
    }

    [Fact]
    public void AReplacedElementIsFound()
    {
        var sanitizer = new HtmlSanitizer();
        sanitizer.ReplaceElement(ElementName.Create(MarkupNamespace.Html, "p"));
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument("<p>", CancellationToken.None).Document;
        var validator = new TreeValidator(new SanitizerValidator(sanitizer.GetConfiguration()));
        Assert.Contains("element 'p'", validator.FindProblem(document));
    }
}
