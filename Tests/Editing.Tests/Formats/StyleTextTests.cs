using HyperText.Dom;
using HyperText.Editing.Formats;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Editing.Tests.Formats;

public sealed class StyleTextTests
{
    [Theory]
    [InlineData(null, "color", "red", "color: red")]
    [InlineData("color: red", "color", "blue", "color: blue")]
    [InlineData("color: red; margin: 0", "color", "blue", "color: blue; margin: 0")]
    [InlineData("color: red; margin: 0", "color", null, "margin: 0")]
    [InlineData("color: red", "color", null, null)]
    [InlineData("mso-x: \"a;b\"; color: red", "color", null, "mso-x: \"a;b\"")]
    [InlineData("background: url(a;b)", "color", "red", "background: url(a;b); color: red")]

    // A shorthand after the property would win.
    [InlineData("font: 12px Arial", "font-size", "14px", "font: 12px Arial; font-size: 14px")]
    [InlineData("font-size: 9px; font: bold 12px Arial", "font-size", "14px", "font-size: 14px; font-style: normal; font-weight: bold; line-height: normal; font-family: Arial")]
    [InlineData("font: italic 12px/1.5 Arial, serif", "font-style", null, "font-weight: normal; font-size: 12px; line-height: 1.5; font-family: Arial, serif")]
    [InlineData("background: red", "background-color", null, null)]
    [InlineData("background: red url(a.png)", "background-color", null, "background-image: url(\"a.png\")")]
    public void SetsAProperty(string? text, string property, string? value, string? expected)
    {
        var element = CreateElement(text);
        StyleText.Set(element, property, value);
        Assert.Equal(expected, element.GetAttribute(HtmlAttribute.Style));
    }

    [Theory]
    [InlineData("font-size: 12px", "font-size", true)]
    [InlineData("FONT: 12px Arial", "font-size", true)]
    [InlineData("font-family: Arial", "font-size", false)]
    [InlineData("font-size", "font-size", false)]
    [InlineData(null, "font-size", false)]
    public void KnowsShorthands(string? text, string property, bool expected)
    {
        Assert.Equal(expected, StyleText.IsSet(CreateElement(text), property));
    }

    private static Element CreateElement(string? text)
    {
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument("", TestContext.Current.CancellationToken).Document;
        var element = document.CreateElement(HtmlTag.P);
        if (text is not null)
        {
            element.SetAttribute(HtmlAttribute.Style, text);
        }

        return element;
    }
}
