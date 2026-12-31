using System.Threading;
using HyperText.Dom;
using Xunit;

namespace HyperText.Parsing.Tests;

// The expected trees follow the browser tests for templates with a "for" attribute.
public sealed class TemplatePatchTests
{
    [Theory]
    [InlineData("<div><?start name=\"p\">Old content</div><template for=p>New content</template>", "| <div>\n|   \"New content\"")]
    [InlineData("<div><?start name=\"p\">Old<?end> content</div><template for=p>New</template>", "| <div>\n|   \"New\"\n|   \" content\"")]
    [InlineData("<div><?marker name=\"p\"> content</div><template for=p>New</template>", "| <div>\n|   \"New\"\n|   \" content\"")]
    [InlineData("<div>New <?marker name=\"p\"></div><template for=p>content</template>", "| <div>\n|   \"New content\"")]
    [InlineData("<div><?marker name=\"a\">b<?marker name=\"a\"></div><template for=a>X</template>", "| <div>\n|   \"X\"\n|   \"b\"\n|   <?marker name=\"a\"?>")]
    [InlineData("<div><?marker name=\"b\"></div><template for=b>X<?marker name=\"b\"></template><template for=b>Y</template>", "| <div>\n|   \"XY\"")]
    [InlineData("<div><?start name=\"a\">1<?start name=\"b\">2<?end>3<?end></div><template for=a>X</template>", "| <div>\n|   \"X\"")]
    [InlineData("<div><?start name=\"a\">1<?start name=\"b\">2<?end>3</div><template for=b>X</template>", "| <div>\n|   <?start name=\"a\"?>\n|   \"1\"\n|   \"X\"\n|   \"3\"")]
    [InlineData("<div><?marker name=\"a\"></div><template for=a><table>x<tr></table></template>", "| <div>\n|   \"x\"\n|   <table>\n|     <tbody>\n|       <tr>")]
    [InlineData("<div><?start name=\"o\">x<?end></div><template for=o>1<?marker name=\"i\">3<template for=i>2</template></template>", "| <div>\n|   \"12\"\n|   \"3\"")]
    [InlineData("<div><?marker name=\"a\"></div><template for=a><b>x", "| <div>\n|   <b>\n|     \"x\"")]
    public void TheContentGoesToTheMarker(string markup, string expected)
    {
        Assert.Equal(expected, Parse(markup));
    }

    [Theory]
    [InlineData("<div></div><template for=a>x</template>", "| <div>\n| <template>\n|   for=\"a\"\n|   content\n|     \"x\"")]
    [InlineData("<?marker name=\"A\"><template for=a>x</template>", "| <?marker name=\"A\"?>\n| <template>\n|   for=\"a\"\n|   content\n|     \"x\"")]
    [InlineData("<?marker name=\"\"><template for>x</template>", "| <?marker name=\"\"?>\n| <template>\n|   for=\"\"\n|   content\n|     \"x\"")]
    [InlineData("<?marker name=a><template for=a>x</template>", "| <?marker name=a?>\n| <template>\n|   for=\"a\"\n|   content\n|     \"x\"")]
    [InlineData("<?marker name=\"a\"><p><template for=a>x</template>", "| <?marker name=\"a\"?>\n| <p>\n|   <template>\n|     for=\"a\"\n|     content\n|       \"x\"")]
    public void WithoutAMarkerNearbyTheTemplateIsAnOrdinaryOne(string markup, string expected)
    {
        Assert.Equal(expected, Parse(markup));
    }

    // In a table, white space waits for the next tag, which can be the start or the end of the
    // template.
    [Theory]
    [InlineData("<table><?start name=\"a\"><!--old--> <template for=a><tr></template></table>", "| <table>\n|   \" \"\n|   <tr>")]
    [InlineData("<table><?marker name=\"a\"><template for=a><caption></caption> </template></table>", "| <table>\n|   <caption>\n|   \" \"")]
    public void WhiteSpaceInATableIsNotOldContent(string markup, string expected)
    {
        Assert.Equal(expected, Parse(markup));
    }

    [Fact]
    public void ATemplateInTheBodyAlsoFindsMarkersInTheHead()
    {
        const string Markup = "<!DOCTYPE html><head><?marker name=\"a\"></head><body><template for=a><title>x</title></template>";
        const string Expected = """
            | <!DOCTYPE html>
            | <html>
            |   <head>
            |     <title>
            |       "x"
            |   <body>
            """;
        var document = CreateParser().ParseDocument(Markup, CancellationToken.None).Document;
        TreeCheck.Run(document);
        Assert.Equal(Expected, TreeLog.Describe(document));
    }

    [Fact]
    public void AShadowTreeCanContainAPatch()
    {
        const string Markup = "<div><template shadowrootmode=open><p><?start name=\"p\">old<?end></p><template for=p>new</template></template></div>";
        const string Expected = """
            | <div>
            |   shadow root
            |     <p>
            |       "new"
            """;
        Assert.Equal(Expected, Parse(Markup));
    }

    private static string Parse(string markup)
    {
        var context = new Document().CreateElement(HtmlTag.Div);
        var fragment = CreateParser().ParseFragment(markup, context, CancellationToken.None).Fragment;
        TreeCheck.Run(fragment);
        return TreeLog.Describe(fragment);
    }

    private static HtmlParser CreateParser()
    {
        return new HtmlParser(new HtmlParserOptions());
    }
}
