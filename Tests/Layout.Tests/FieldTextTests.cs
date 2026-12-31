using System.Linq;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Layout.Styles;
using Xunit;

namespace HyperText.Layout.Tests;

// The texts in form fields
public sealed class FieldTextTests
{
    // The user would not see several spaces while typing them.
    [Theory]
    [InlineData("<textarea id=x style='white-space: nowrap'>a  b</textarea>", false)]
    [InlineData("<textarea id=x style='white-space: normal'>a  b</textarea>", false)]
    [InlineData("<textarea id=x style='white-space: normal' readonly>a  b</textarea>", true)]
    [InlineData("<textarea id=x style='white-space: normal' disabled>a  b</textarea>", true)]
    [InlineData("<input id=x style='white-space: normal' value='a  b' disabled>", false)]
    public void SpacesStayInEditableText(string markup, bool collapsesSpaces)
    {
        using var page = new UpdatedPage(markup);
        Assert.Equal(collapsesSpaces, FindText(page.GetBox("x"))!.Style.CollapsesSpaces);
    }

    // The text in place of the image of a button is a part of the line only if the button is.
    [Theory]
    [InlineData("<input type=image alt='aaa' style='display: inline'>", true)]
    [InlineData("<input type=image alt='aaa'>", false)]
    [InlineData("<img alt='aaa' style='display: inline'>", false)]
    public void TextOfMissingImageCanBeInline(string markup, bool isInline)
    {
        using var page = new UpdatedPage($"<p id=x>{markup}</p>");
        var image = ((LayoutContainer)page.GetBox("x")).Children[0];
        Assert.Equal("aaa", FindText(image)?.Text);
        Assert.Equal(isInline, image is LayoutInline);
    }

    // Chrome has different separators on Windows and elsewhere, and an application can have one of
    // its own.
    [Theory]
    [InlineData(" ", "12/28/2026 08:30 AM")]
    [InlineData(", ", "12/28/2026, 08:30 AM")]
    public void SeparatorIsBetweenDateAndTime(string separator, string expected)
    {
        using var page = new UpdatedPage("<input id=x type=datetime-local value=2026-12-28T08:30>");
        var input = Assert.IsType<InputElement>(page.GetElement("x"));
        var texts = new FieldTexts { DateTimeSeparator = separator };
        Assert.Equal(expected, string.Concat(DateFieldFormat.CreateParts(input, texts).Select(static part => part.Text)).Replace('\u202F', ' '));
    }

    private static LayoutText? FindText(LayoutNode node)
    {
        if (node is LayoutContainer container)
        {
            foreach (var child in container.Children)
            {
                if (FindText(child) is { } text)
                {
                    return text;
                }
            }
        }

        return node as LayoutText;
    }
}
