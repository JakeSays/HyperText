using System.Linq;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Parsing.Tests;

// The expected trees follow the browser tests for declarative shadow roots.
public sealed class ShadowRootTests
{
    [Theory]
    [InlineData("open", ShadowRootMode.Open)]
    [InlineData("CLOSED", ShadowRootMode.Closed)]
    public void ATemplateCreatesAShadowRoot(string mode, ShadowRootMode expected)
    {
        var host = ParseHost($"<div><template shadowrootmode={mode}><slot></slot></template>light</div>", true);
        Assert.Equal(expected, host.ShadowRoot?.Options.Mode);
        Assert.True(host.ShadowRoot?.IsDeclarative);
        Assert.Same(host, host.ShadowRoot?.Host);
        Assert.Equal("| shadow root\n|   <slot>\n| \"light\"", DescribeHost(host));
    }

    [Theory]
    [InlineData("<div><template shadowrootmode=>a</template></div>")]
    [InlineData("<div><template shadowrootmode=invalid>a</template></div>")]
    [InlineData("<div><template shadowroot=open>a</template></div>")]
    [InlineData("<ul><template shadowrootmode=open>a</template></ul>")]
    [InlineData("<font-face><template shadowrootmode=open>a</template></font-face>")]
    [InlineData("<b><template shadowrootmode=open>a</template></b>")]
    public void OtherwiseTheTemplateIsAnOrdinaryOne(string markup)
    {
        var host = ParseHost(markup, true);
        Assert.Null(host.ShadowRoot);
        var template = Assert.IsType<TemplateElement>(host.FirstChild);
        Assert.Equal("| \"a\"", TreeLog.Describe(template.Contents));
    }

    [Theory]
    [InlineData("<my-element><template shadowrootmode=open>a</template></my-element>")]
    [InlineData("<h1><template shadowrootmode=open>a</template></h1>")]
    [InlineData("<span>b<template shadowrootmode=open>a</template></span>")]
    public void SomeElementsCanHaveAShadowRoot(string markup)
    {
        var host = ParseHost(markup, true);
        Assert.NotNull(host.ShadowRoot);
        Assert.Equal("| \"a\"", TreeLog.Describe(host.ShadowRoot));
    }

    [Fact]
    public void OnlyTheFirstTemplateCounts()
    {
        const string Markup = "<div><template shadowrootmode=open>a</template><template shadowrootmode=closed>b</template></div>";
        var host = ParseHost(Markup, true);
        Assert.Equal("| \"a\"", TreeLog.Describe(host.ShadowRoot!));
        Assert.Equal(ShadowRootMode.Open, host.ShadowRoot!.Options.Mode);
        Assert.IsType<TemplateElement>(host.FirstChild);
    }

    [Fact]
    public void ShadowRootsCanBeNested()
    {
        const string Markup = "<div><template shadowrootmode=open><p><template shadowrootmode=closed>a</template>b</p></template></div>";
        const string Expected = """
            | shadow root
            |   <p>
            |     shadow root
            |       "a"
            |     "b"
            """;
        var host = ParseHost(Markup, true);
        Assert.Equal(Expected, DescribeHost(host));
    }

    [Fact]
    public void TheAttributesDecideTheOptions()
    {
        const string Attributes = "shadowrootdelegatesfocus shadowrootclonable shadowrootserializable shadowrootslotassignment=Manual shadowrootreferencetarget=x";
        var options = ParseHost($"<div><template shadowrootmode=open {Attributes}></template></div>", true).ShadowRoot!.Options;
        Assert.True(options.DelegatesFocus);
        Assert.True(options.IsClonable);
        Assert.True(options.IsSerializable);
        Assert.Equal(SlotAssignmentMode.Manual, options.SlotAssignment);
        Assert.Equal("x", options.ReferenceTarget);
    }

    [Fact]
    public void WithoutAttributesTheOptionsAreOff()
    {
        var options = ParseHost("<div><template shadowrootmode=open></template></div>", true).ShadowRoot!.Options;
        Assert.False(options.DelegatesFocus);
        Assert.False(options.IsClonable);
        Assert.False(options.IsSerializable);
        Assert.Equal(SlotAssignmentMode.ByName, options.SlotAssignment);
        Assert.Null(options.ReferenceTarget);
    }

    [Theory]
    [InlineData("<div><template shadowrootmode=open><b>a", "| shadow root\n|   <b>\n|     \"a\"")]
    [InlineData("<div><template shadowrootmode=open><table>a<tr><td>b", "| shadow root\n|   \"a\"\n|   <table>\n|     <tbody>\n|       <tr>\n|         <td>\n|           \"b\"")]
    public void MissingEndTagsAndMisplacedTextStayInside(string markup, string expected)
    {
        var host = ParseHost(markup, true);
        Assert.Equal(expected, DescribeHost(host));
    }

    [Fact]
    public void AnOptionSwitchesShadowRootsOff()
    {
        var host = ParseHost("<div><template shadowrootmode=open>a</template></div>", false);
        Assert.Null(host.ShadowRoot);
        Assert.IsType<TemplateElement>(host.FirstChild);
    }

    private static string DescribeHost(Element host)
    {
        var lines = TreeLog.Describe(host.Parent!).Split('\n').Skip(1).Select(line => $"| {line[4..]}");
        return string.Join('\n', lines);
    }

    private static Element ParseHost(string markup, bool allowsShadowRoots)
    {
        var parser = new HtmlParser(new HtmlParserOptions(allowsShadowRoots: allowsShadowRoots));
        var context = new Document().CreateElement(HtmlTag.Div);
        var fragment = parser.ParseFragment(markup, context, CancellationToken.None).Fragment;
        TreeCheck.Run(fragment);
        return Assert.IsType<Element>(fragment.FirstChild, false);
    }
}
