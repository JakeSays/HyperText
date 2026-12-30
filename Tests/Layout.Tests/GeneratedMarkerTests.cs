using System.Text;
using HyperText.Layout.Boxes;
using HyperText.Layout.Lists;
using Xunit;

namespace HyperText.Layout.Tests;

// List items that are generated content of an element
public sealed class GeneratedMarkerTests
{
    private const string StyleSheet = """
        .before::before { display: list-item; content: "a"; list-style-type: decimal }
        .after::after { display: list-item; content: "b"; list-style-type: decimal }
        .own::before::marker { content: "+" }
        .none::before::marker { content: none }
        """;

    // These items also count for the numbers of all others.
    [Theory]
    [InlineData("<div class=before>x</div>", "1. a|x")]
    [InlineData("<div class='before after'>x</div>", "1. a|x|2. b")]
    [InlineData("<ol><li>x<li>y</ol>", "1. x|2. y")]
    [InlineData("<ol class=before><li>x<li>y</ol>", "1. a|2. x|3. y")]
    [InlineData("<ol><li class=after>x<li>y</ol>", "1. x|2. b|3. y")]
    [InlineData("<ol start=5><li class=before>x<li>y</ol>", "5. 6. a|x|7. y")]
    [InlineData("<ol reversed class='before after'><li>x<li>y</ol>", "4. a|3. x|2. y|1. b")]
    [InlineData("<ol reversed class=missing><li>x<li>y</ol>", "2. x|1. y")]
    [InlineData("<div class='before own'>x</div>", "+a|x")]
    [InlineData("<ol class='before none'><li>x</ol>", "a|2. x")]
    public void ItemHasNumber(string markup, string expected)
    {
        using var page = new UpdatedPage(markup, StyleSheet);

        Assert.Equal(expected, Describe(page.Tree.Root));
    }

    // The boxes of the other elements stay, but their numbers must not.
    [Fact]
    public void UpdateChangesNumbers()
    {
        using var page = new UpdatedPage("<ol><li id=a>x<li class=before>y<li>z</ol>", StyleSheet);
        Assert.Equal("1. x|2. 3. a|y|4. z", Describe(page.Tree.Root));

        page.GetElement("a").Remove();
        page.Update();
        page.Check();
        Assert.Equal("1. 2. a|y|3. z", Describe(page.Tree.Root));
    }

    [Fact]
    public void MarkerStaysOutsideOfText()
    {
        using var page = new UpdatedPage("<div id=d class=before>x</div>", StyleSheet);
        var item = Assert.IsType<LayoutBlock>(((LayoutBlock)page.GetBox("d")).Children[0]);

        Assert.True(item.IsListItem);
        Assert.Equal(ListMarkerKind.Text, item.Marker?.MarkerKind);
    }

    // The text of all blocks, with a line between them
    private static string Describe(LayoutNode root)
    {
        var text = new StringBuilder();
        AddText(root, text);
        return text.ToString();
    }

    private static void AddText(LayoutNode node, StringBuilder text)
    {
        if (node is LayoutText { Text: var content })
        {
            text.Append(content);
            return;
        }

        if (node is not LayoutContainer container)
        {
            return;
        }

        // A marker is in front of the text in the same line.
        var isInNewLine = node is LayoutBlock and not LayoutListMarker && text.Length > 0 && text[^1] is not (' ' or '|');
        if (isInNewLine)
        {
            text.Append('|');
        }

        foreach (var child in container.Children)
        {
            AddText(child, text);
        }
    }
}
