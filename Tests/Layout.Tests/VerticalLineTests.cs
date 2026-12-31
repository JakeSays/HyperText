using System.Linq;
using HyperText.Layout.Inline;
using Xunit;

namespace HyperText.Layout.Tests;

// Lines that run from the top to the bottom
public sealed class VerticalLineTests
{
    // The first documents show one rule each, and the others are random.
    [Fact]
    public void VerticalLinesAreLikeInChrome()
    {
        ElementPlaces.CheckFile("VerticalLines.txt", includesTexts: true);
    }

    // An element with "display: contents" does not have lines of its own, so its text stands like
    // the text around it.
    [Theory]
    [InlineData("horizontal-tb", "vertical-rl")]
    [InlineData("vertical-rl", "horizontal-tb")]
    [InlineData("vertical-lr", "sideways-lr")]
    public void TextHasWritingModeOfLine(string lineMode, string contentMode)
    {
        const string StyleSheet = "span { display: contents } span::after { display: contents; content: 'c' }";
        using var page = new UpdatedPage($"<div id=x style=\"writing-mode: {lineMode}\">a<span style=\"writing-mode: {contentMode}\">b</span></div>", StyleSheet);
        var box = page.GetBox("x");
        var texts = box.LastResult!.Box.Lines.Where(static item => item.Kind is LineItemKind.Text).ToList();
        Assert.Equal(3, texts.Count);
        Assert.All(texts, item => Assert.Equal(box.Style.Text.WritingMode, item.Style.Text.WritingMode));
    }

    // Characters side by side in a vertical line are a box of their own, which follows the text.
    [Theory]
    [InlineData("a<span id=x>12</span>b")]
    [InlineData("a<span id=x>12</span><span>34</span>b")]
    [InlineData("a<span id=x></span>b")]
    public void ChangedCombinedTextIsLikeNewPage(string content)
    {
        const string StyleSheet = "div { writing-mode: vertical-rl; height: 100px } span { text-combine-upright: all }";
        string[] newTexts = ["", "1", "123", "1 2", "a<b"];
        foreach (var newText in newTexts)
        {
            using var page = new UpdatedPage($"<div>{content}</div>", StyleSheet);
            page.GetElement("x").TextContent = newText;
            page.Update();
            page.Check();
        }
    }
}
