using HyperText.Dom;
using HyperText.Layout.Formulas;
using HyperText.Parsing;
using HyperText.Style.Selectors;
using Xunit;

namespace HyperText.Layout.Tests.Formulas;

public sealed class FormulaTextTests
{
    [Theory]
    [InlineData("<mfrac><mn>1</mn><mn>2</mn></mfrac>", "1/2")]
    [InlineData("<mfrac><mrow><mi>a</mi><mo>+</mo><mi>b</mi></mrow><mrow><mn>2</mn></mrow></mfrac>", "(a+b)/2")]
    [InlineData("<msup><mi>x</mi><mn>2</mn></msup><mo>+</mo><msub><mi>x</mi><mrow><mi>i</mi><mo>,</mo><mi>j</mi></mrow></msub>", "x^2+x_(i,j)")]
    [InlineData("<msqrt><mi>a</mi><mi>b</mi></msqrt><mroot><mi>x</mi><mn>3</mn></mroot>", "\u221A(ab)\u221A[3](x)")]
    [InlineData("<munderover><mo>∑</mo><mrow><mi>n</mi><mo>=</mo><mn>1</mn></mrow><mi>∞</mi></munderover><mi>n</mi>", "∑_(n=1)^∞n")]
    [InlineData("<mmultiscripts><mi>C</mi><mn>6</mn><mrow></mrow><mprescripts></mprescripts><mrow></mrow><mn>12</mn></mmultiscripts>", "^12C_6")]
    [InlineData("<mo>(</mo><mtable><mtr><mtd><mn>1</mn></mtd><mtd><mn>0</mn></mtd></mtr><mtr><mtd><mn>0</mn></mtd><mtd><mi>a</mi></mtd></mtr></mtable><mo>)</mo>", "([1, 0; 0, a])")]
    // Words and numbers beside each other stay separate, and invisible signs disappear.
    [InlineData("<mi>sin</mi><mo>\u2061</mo><mi>x</mi><mn>2</mn>", "sin x 2")]
    [InlineData("<mn>2</mn><mi>a</mi><mi>b</mi>", "2ab")]
    [InlineData("<semantics><mi>x</mi><annotation encoding=\"application/x-tex\">y</annotation></semantics>", "x")]
    // The number of parts does not fit the element.
    [InlineData("<mfrac><mi>x</mi></mfrac><msup><mi>y</mi></msup>", "xy")]
    [InlineData("", "")]
    public void DescribesFormulaInOneLine(string markup, string expected)
    {
        Assert.Equal(expected, Describe("<math>" + markup + "</math>"));
    }

    [Theory]
    [InlineData("<math alttext=\" x \n squared \"><mi>x</mi></math>", "x squared")]
    [InlineData("<math alttext=\" \"><mi>x</mi></math>", "x")]
    public void DescriptionOfAuthorComesFirst(string markup, string expected)
    {
        Assert.Equal(expected, Describe(markup));
    }

    // Such a depth must not end the program.
    [Fact]
    public void DeepFormulasHaveAText()
    {
        const int Depth = 100_000;
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument("<math><msqrt></msqrt></math>", TestContext.Current.CancellationToken).Document;
        var formula = document.QuerySelector("math")!;
        var parent = document.QuerySelector("msqrt")!;
        for (var i = 0; i < Depth; i++)
        {
            parent = (Element)parent.AppendChild(parent.Clone(false));
        }

        Assert.StartsWith("\u221A(\u221A(", FormulaText.Create(formula));
    }

    private static string Describe(string markup)
    {
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(markup, TestContext.Current.CancellationToken).Document;
        return FormulaText.Create(document.QuerySelector("math")!);
    }
}
