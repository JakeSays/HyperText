using System.Text;
using HyperText.Layout.Boxes;
using Xunit;

namespace HyperText.Layout.Tests;

public sealed class QuotationMarkTests
{
    private const string StyleSheet = """
        body { quotes: "A" "Z" "1" "9" }
        .open::before { content: open-quote }
        .close::after { content: close-quote }
        .skip::before { content: no-open-quote }
        .own { contain: style }
        .contents { display: contents }
        """;

    // With "contain: style", the marks in an element do not count for those after it, but the
    // element still starts with the number of open quotes around it.
    [Theory]
    [InlineData("<div class='open close'><b class=open></b></div>", "A19")]
    [InlineData("<div class='open close'><b class='open own'></b></div>", "A1Z")]
    [InlineData("<div class='open close'><b class='close own'></b></div>", "AZZ")]
    [InlineData("<div class='open close'><b class='skip own'></b></div>", "AZ")]
    [InlineData("<div class='open close'><b class='open own contents'></b></div>", "A1Z")]
    [InlineData("<div class='open close'><b class=own><i class=open></i><i class=close></i></b></div>", "A19Z")]
    public void ContainmentLimitsMarks(string markup, string expected)
    {
        using var page = new UpdatedPage(markup, StyleSheet);
        var text = new StringBuilder();
        AddText(page.Tree.Root, text);
        Assert.Equal(expected, text.ToString());
    }

    private static void AddText(LayoutNode node, StringBuilder text)
    {
        if (node is LayoutText { Text: var content })
        {
            text.Append(content);
        }
        else if (node is LayoutContainer container)
        {
            foreach (var child in container.Children)
            {
                AddText(child, text);
            }
        }
    }
}
