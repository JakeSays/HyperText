using Xunit;

namespace HyperText.Style.Tests.Animations;

// Values between two others. The expected ones are those of Chromium.
public sealed class InterpolationTests
{
    [Theory]
    [InlineData("width", "10px", "50%", "calc(12.5% + 7.5px)")]
    [InlineData("width", "auto", "50px", "auto")]
    [InlineData("color", "rgb(0, 0, 0)", "rgb(200, 100, 40)", "rgb(50, 25, 10)")]
    [InlineData("background-color", "transparent", "rgb(200, 100, 40)", "rgba(200, 100, 40, 0.25)")]
    [InlineData("border-left-color", "currentcolor", "rgb(200, 100, 40)", "rgb(50, 25, 10)")]
    [InlineData("z-index", "1", "4", "2")]
    [InlineData("font-weight", "400", "800", "500")]
    [InlineData("opacity", "0", "1", "0.25")]
    public void MixesSimpleValues(string property, string first, string second, string expected)
    {
        Assert.Equal(expected, FindValue(property, first, second));
    }

    // The word stands for half of the thickness of the line, but for at least one pixel.
    [Theory]
    [InlineData("auto", "5px", "2px")]
    [InlineData("0px", "4px 8px", "1px 2px")]
    [InlineData("auto", "auto", "auto")]
    public void MixesInsetsOfLines(string first, string second, string expected)
    {
        Assert.Equal(expected, FindValue("text-decoration-inset", first, second));
    }

    [Theory]
    [InlineData("none", "1px 2px 4px rgb(0, 0, 0)", "rgba(0, 0, 0, 0.25) 0.25px 0.5px 1px")]
    [InlineData("4px 4px rgb(0, 0, 0)", "8px 8px 4px rgb(0, 0, 0)", "rgb(0, 0, 0) 5px 5px 1px")]
    public void MissingShadowIsInvisible(string first, string second, string expected)
    {
        Assert.Equal(expected, FindValue("text-shadow", first, second));
    }

    [Theory]
    [InlineData("none", "brightness(3)", "brightness(1.5)")]
    [InlineData("blur(4px)", "blur(8px) invert(1)", "blur(5px) invert(0.25)")]
    [InlineData("blur(4px)", "invert(1)", "blur(4px)")]
    public void MissingFilterHasNoEffect(string first, string second, string expected)
    {
        Assert.Equal(expected, FindValue("filter", first, second));
    }

    [Theory]
    [InlineData("translateX(10px)", "translateX(50px)", "translateX(20px)")]
    [InlineData("translateX(10px)", "translateY(40px)", "translate3d(7.5px, 10px, 0px)")]
    [InlineData("none", "scale(5) rotate(80deg)", "scale(2, 2) rotate(20deg)")]
    [InlineData("rotate(0deg)", "rotate(720deg)", "rotate(180deg)")]
    [InlineData("scale(1)", "translate(40px)", "matrix(1, 0, 0, 1, 10, 0)")]
    [InlineData("matrix(1, 0, 0, 1, 0, 0)", "matrix(0, 0, 0, 0, 0, 0)", "matrix(1, 0, 0, 1, 0, 0)")]
    public void MixesTransformations(string first, string second, string expected)
    {
        Assert.Equal(expected, FindValue("transform", first, second));
    }

    // The matrix is only known after the layout, because the percentage relates to the box.
    [Fact]
    public void MatrixCanDependOnBox()
    {
        Assert.StartsWith("-internal-mix(", FindValue("transform", "rotate(10deg)", "translate(50%)"));
    }

    [Theory]
    [InlineData("0px 0px, 100px 100px", "40px 40px", "10px 10px, 85px 85px")]
    [InlineData("0px 0px, 0px 0px", "4px 4px, 8px 8px, 12px 12px", "1px 1px, 2px 2px, 3px 3px, 1px 1px, 2px 2px, 3px 3px")]
    public void ListsRepeat(string first, string second, string expected)
    {
        Assert.Equal(expected, FindValue("background-size", first, second));
    }

    [Theory]
    [InlineData("1fr 1fr", "5fr 100px", "2fr 1fr")]
    [InlineData("[a] 10px", "[b] 50px", "[a] 20px")]
    [InlineData("repeat(2, 10px)", "repeat(2, 50px)", "repeat(2, 20px)")]
    public void TracksChangeOneByOne(string first, string second, string expected)
    {
        Assert.Equal(expected, FindValue("grid-template-columns", first, second));
    }

    [Theory]
    [InlineData("circle(10px at 0px 0px)", "circle(50px at 40px 80px)", "circle(20px at 10px 20px)")]
    [InlineData("polygon(0px 0px, 4px 4px)", "polygon(4px 4px, 8px 8px)", "polygon(1px 1px, 5px 5px)")]
    [InlineData("polygon(0px 0px)", "polygon(4px 4px, 8px 8px)", "polygon(0px 0px)")]
    [InlineData("path(\"M 0 0 h 4\")", "path(\"M 4 4 H 12\")", "path(\"M 1 1 H 6\")")]
    [InlineData("path(\"M 0 0 H 4\")", "shape(from 4px 4px, hline to 8px)", "shape(from 1px 1px, hline to 5px)")]
    public void MixesShapes(string first, string second, string expected)
    {
        Assert.Equal(expected, FindValue("clip-path", first, second));
    }

    [Theory]
    [InlineData("visibility", "hidden", "visible", "visible")]
    [InlineData("display", "none", "block", "block")]
    [InlineData("float", "left", "right", "left")]
    public void ShowsElementAsLongAsPossible(string property, string first, string second, string expected)
    {
        Assert.Equal(expected, FindValue(property, first, second));
    }

    // A list with many entries would become much longer than both.
    [Fact]
    public void LimitsLengthOfValue()
    {
        const string Rule = "@keyframes change { from { background-size: 1px, 2px; } to { background-size: 1px, 2px, 3px; } }";
        const string Markup = $"<style>{Rule}</style><p id=t style='animation: change 4s linear -1s'>x";
        using var document = new StyledDocument(Markup, new StyleOptions(maximumInterpolatedPartCount: 5), playsAnimations: true);

        Assert.Equal("1px, 2px", document.GetValue("t", "background-size").Replace(" auto", ""));
    }

    // The value after a quarter of the time
    private static string FindValue(string property, string first, string second)
    {
        var rule = $"@keyframes change {{ from {{ {property}: {first}; }} to {{ {property}: {second}; }} }}";
        using var document = new StyledDocument($"<style>{rule}</style><p id=t style='animation: change 4s linear -1s'>x", playsAnimations: true);
        return document.GetValue("t", property);
    }
}
