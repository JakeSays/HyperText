using System.Collections.Generic;
using HyperText.Layout.Boxes;
using Xunit;

namespace HyperText.Layout.Tests;

// The numbers of the functions "counter()" and "counters()"
public sealed class CounterTests
{
    // The rule adds a number in front of each "p" element.
    private const string StyleSheet = "p::before { counter-increment: c; content: counter(c) } i::before { content: counters(c, '.') }";

    // A counter is there for the following siblings of its element as well. If the page never
    // starts one, each part has its own.
    [Theory]
    [InlineData("<p></p><p></p>", "1 1")]
    [InlineData("<div style='counter-reset: c 5'><p></p></div><p></p>", "6 7")]
    [InlineData("<div><div style='counter-reset: c 5'><p></p></div></div><p></p>", "6 1")]
    [InlineData("<div style='counter-reset: c 1'><div style='counter-reset: c 2'><i></i></div><i></i></div>", "1.2 1")]
    [InlineData("<div style='counter-set: c 7'></div><p></p>", "8")]
    // A step that leaves the range of the numbers does not have any effect.
    [InlineData("<div style='counter-reset: c 2147483646'><p></p><p></p><p></p></div>", "2147483647 2147483647 2147483647")]
    [InlineData("<div style='counter-reset: c 2000000000; counter-increment: c 2000000000'><i></i></div>", "2000000000")]
    [InlineData("<div style='counter-reset: c -2000000000'><div style='counter-increment: c -2000000000'><i></i></div></div>", "-2000000000")]
    public void ContentHasNumber(string markup, string expected)
    {
        using var page = new UpdatedPage(markup, StyleSheet);
        var texts = new List<string>();
        AddTexts(page.Tree.Root, texts);
        Assert.Equal(expected, string.Join(' ', texts));
    }

    private static void AddTexts(LayoutNode node, List<string> texts)
    {
        if (node is LayoutText text)
        {
            texts.Add(text.Text);
        }
        else if (node is LayoutContainer container)
        {
            foreach (var child in container.Children)
            {
                AddTexts(child, texts);
            }
        }
    }
}
