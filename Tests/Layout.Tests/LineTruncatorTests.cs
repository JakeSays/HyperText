using System.Linq;
using HyperText.Dom.Elements;
using HyperText.Layout.Fragments;
using HyperText.Layout.Inline;
using HyperText.Style;
using Xunit;

namespace HyperText.Layout.Tests;

// The ellipsis at the end of lines that are too long
public sealed class LineTruncatorTests
{
    private const string StyleSheet = "div, input, textarea { font: 10px Ahem; width: 55px; height: 40px; overflow: hidden; white-space: nowrap; text-overflow: ellipsis }";

    // A field cuts off its lines like a block, but only as long as it does not have the focus.
    [Theory]
    [InlineData("<input id=x value=abcdefgh>", 1)]
    [InlineData("<input id=x value=abc>", 0)]
    [InlineData("<input id=x placeholder=abcdefgh>", 1)]
    [InlineData("<textarea id=x>abcdefgh\nabc\nabcdefgh</textarea>", 2)]
    [InlineData("<textarea id=x style='overflow: auto'>abcdefgh</textarea>", 1)]
    [InlineData("<textarea id=x style='text-overflow: clip'>abcdefgh</textarea>", 0)]
    [InlineData("<textarea id=x style='white-space: pre-wrap; overflow-wrap: anywhere'>abcdefgh</textarea>", 0)]
    public void FieldEndsWithEllipsis(string markup, int expected)
    {
        using var page = new UpdatedPage(markup, StyleSheet);
        Assert.Equal(expected, CountEllipses(page));
        var field = (HtmlElement)page.GetElement("x");
        field.Focus();
        page.Update();
        Assert.Equal(0, CountEllipses(page));
        field.Blur();
        page.Update();
        Assert.Equal(expected, CountEllipses(page));
    }

    // The lines around the caret are complete. A block inside of the element has a style of its
    // own.
    [Theory]
    [InlineData("abcdefgh", 0)]
    [InlineData("abcdefgh<p>x</p>", 0)]
    [InlineData("<div>abcdefgh</div>", 1)]
    public void BlockWithCaretIsComplete(string content, int expected)
    {
        using var page = new UpdatedPage($"<div id=x>{content}</div>", StyleSheet);
        Assert.Equal(1, CountEllipses(page));
        var element = page.GetElement("x");
        page.Tree.CaretElement = element;
        ElementStyle.InvalidateLayout(element);
        page.Update();
        Assert.Equal(expected, CountEllipses(page));
    }

    private static int CountEllipses(UpdatedPage page)
    {
        return CountEllipses(page.GetBox("x").LastResult!.Box);
    }

    private static int CountEllipses(BoxFragment box)
    {
        return box.Lines.Count(static item => item.Kind is LineItemKind.GeneratedText) + box.Children.Sum(static child => CountEllipses(child.Fragment));
    }
}
