using Xunit;

namespace HyperText.Layout.Tests.Formulas;

public sealed class FormulaLayoutTests
{
    [Fact]
    public void PlacesAreLikeInChrome()
    {
        ElementPlaces.CheckFile("Formulas.txt");
    }

    // Styles for the first line or letter do not have an effect in formulas.
    [Theory]
    [InlineData("::first-line")]
    [InlineData("::first-letter")]
    public void FirstLineIsLikeOthers(string selector)
    {
        Assert.Equal(
            "style; math [8 8 40 20]; mtext [8 8 40 20]",
            ElementPlaces.Describe($"<body><style>mtext{selector} {{ font-size: 50px }}</style><math><mtext>ab</mtext></math></body>")["body [8 8 784 20]; ".Length..]);
    }

    // The standard demands several lines for a long text. Chrome only displays the first one.
    [Fact]
    public void LongTextHasSeveralLines()
    {
        Assert.Equal(
            "body [8 8 784 40]; div [8 8 60 40]; math [8 8 60 40]; mtext [8 8 60 40]",
            ElementPlaces.Describe("<body><div style=\"width: 60px\"><math><mtext>abc de</mtext></math></div></body>"));
    }
}
