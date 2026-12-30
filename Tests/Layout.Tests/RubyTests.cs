using Xunit;

namespace HyperText.Layout.Tests;

// Small text above or beside other text, and emphasis marks
public sealed class RubyTests
{
    // The first documents show one rule each, and the others are random.
    [Fact]
    public void RubyTextIsLikeInChrome()
    {
        ElementPlaces.CheckFile("Ruby.txt", includesTexts: true);
    }

    [Theory]
    [InlineData("one <ruby>two<rt id=y>a</rt></ruby> three")]
    [InlineData("one <ruby>t<rt id=y>a</rt>wo<rt>b</rt></ruby> three")]
    [InlineData("one <ruby>two<rt>a <ruby>b<rt id=y>c</rt></ruby></rt></ruby> three")]
    [InlineData("one <ruby style=\"ruby-position: under\">two<rt id=y>a</rt></ruby> three<br><ruby>four<rt>d</rt></ruby>")]
    [InlineData("one <span id=y>two</span> <ruby>three<rt>a</rt></ruby> four")]
    public void ChangedAnnotationIsLikeNewPage(string content)
    {
        string[] newTexts = ["", "x", "a long annotation over the text", "\u65E5\u672C"];
        foreach (var newText in newTexts)
        {
            using var page = new UpdatedPage($"<div style=\"width: 150px\"><p>zero</p>{content}</div>");
            page.GetElement("y").TextContent = newText;
            page.Update();
            page.Check();
        }
    }
}
