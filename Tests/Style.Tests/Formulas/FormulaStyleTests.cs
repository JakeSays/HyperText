using Xunit;

namespace HyperText.Style.Tests.Formulas;

public sealed class FormulaStyleTests
{
    // Each level of scripts has 71 percent of the size around it, unless the font defines other
    // sizes.
    [Theory]
    [InlineData("<msup><mi>x</mi><mi id=\"a\">y</mi></msup>", "14.2px")]
    [InlineData("<msup><mi>x</mi><msup><mi>y</mi><mi id=\"a\">z</mi></msup></msup>", "10.082px")]
    [InlineData("<mfrac><mi id=\"a\">x</mi><mi>y</mi></mfrac>", "14.2px")]
    [InlineData("<mstyle displaystyle=\"true\"><mfrac><mi id=\"a\">x</mi><mi>y</mi></mfrac></mstyle>", "20px")]
    [InlineData("<mroot><mi>x</mi><mi id=\"a\">y</mi></mroot>", "10.082px")]
    [InlineData("<mstyle scriptlevel=\"+1\"><mi id=\"a\">x</mi></mstyle>", "14.2px")]
    [InlineData("<msup><mi>x</mi><mstyle scriptlevel=\"0\"><mi id=\"a\">y</mi></mstyle></msup>", "20px")]
    [InlineData("<mi id=\"a\" mathsize=\"30px\">x</mi>", "30px")]
    [InlineData("<mi id=\"a\" mathsize=\"150%\">x</mi>", "30px")]
    // The keywords of older versions of the standard do not have an effect.
    [InlineData("<mi id=\"a\" mathsize=\"big\">x</mi>", "20px")]
    public void ScriptsAreSmaller(string markup, string expected)
    {
        Assert.Equal(expected, GetValue(markup, "font-size"));
    }

    [Theory]
    [InlineData("<mi id=\"a\">x</mi>", "text-transform", "math-auto")]
    [InlineData("<mi id=\"a\" mathvariant=\"normal\">x</mi>", "text-transform", "none")]
    [InlineData("<mi id=\"a\" mathcolor=\"red\">x</mi>", "color", "rgb(255, 0, 0)")]
    [InlineData("<mi id=\"a\" mathbackground=\"#0f0\">x</mi>", "background-color", "rgb(0, 255, 0)")]
    [InlineData("<mstyle displaystyle=\"true\"><mi id=\"a\">x</mi></mstyle>", "math-style", "normal")]
    [InlineData("<msub><mi>x</mi><mi id=\"a\">y</mi></msub>", "math-shift", "compact")]
    [InlineData("<mi id=\"a\" dir=\"rtl\">x</mi>", "direction", "rtl")]
    [InlineData("<mrow id=\"a\"></mrow>", "display", "block math")]
    public void AttributesAndElementsHaveStyles(string markup, string property, string expected)
    {
        Assert.Equal(expected, GetValue(markup, property));
    }

    [Theory]
    [InlineData("<math id=\"a\"></math>", "math", "compact")]
    [InlineData("<math id=\"a\" display=\"block\"></math>", "block math", "normal")]
    [InlineData("<math id=\"a\" displaystyle=\"true\"></math>", "math", "normal")]
    public void FormulaCanHaveParagraphOfItsOwn(string markup, string display, string mathStyle)
    {
        using var document = new StyledDocument("<!DOCTYPE html>" + markup);
        Assert.Equal(display, document.GetValue("a", "display"));
        Assert.Equal(mathStyle, document.GetValue("a", "math-style"));
    }

    private static string GetValue(string markup, string property)
    {
        using var document = new StyledDocument("<!DOCTYPE html><style>math { font-size: 20px }</style><math>" + markup + "</math>");
        return document.GetValue("a", property);
    }
}
