using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Text;

// Lines at texts. A text consists of tabs with a width of 10 pixels, and a thick line goes through
// it. The character "|" stands for a tab.
public sealed class DecorationTests
{
    private const string Style =
        """
        <style>
        div { white-space: pre; tab-size: 10px }
        u { text-decoration: line-through 10px red }
        s { text-decoration: line-through 10px blue }
        </style>
        """;

    // An element needs a box for a line of its own, but the lines of the elements around it always
    // go through its text.
    [Theory]
    [InlineData("<u>||</u>|", "rr----")]
    [InlineData("<u>||<s>||</s></u>|", "rrbb--")]
    [InlineData("<u style='display: contents'>||<b>||</b></u>|", "------")]
    [InlineData("<u>||<s style='display: contents'>||<b>|</b></s></u>|", "rrrrr-")]
    public void LineBelongsToBox(string markup, string expected)
    {
        using var page = new DrawnPage($"{Style}<div>{markup.Replace("|", "&#9;")}</div>");
        Assert.Equal(expected, page.DescribeRow(0, 6));
    }
}
