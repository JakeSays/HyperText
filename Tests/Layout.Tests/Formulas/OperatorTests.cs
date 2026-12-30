using System.Linq;
using HyperText.Layout.Formulas;
using HyperText.Parsing;
using HyperText.Style.Selectors;
using Xunit;

namespace HyperText.Layout.Tests.Formulas;

public sealed class OperatorTests
{
    // The spaces are in 18ths of the size of the font.
    [Theory]
    [InlineData("<mi>a</mi><mo>+</mo><mi>b</mi>", 4, 4, "")]
    [InlineData("<mi>a</mi><mo>=</mo><mi>b</mi>", 5, 5, "")]
    // The form depends on the place of the operator.
    [InlineData("<mo>-</mo><mi>b</mi>", 0, 0, "")]
    [InlineData("<mi>a</mi><mo>!</mo>", 0, 0, "")]
    [InlineData("<mo form=\"infix\">-</mo><mi>b</mi>", 4, 4, "")]
    [InlineData("<mo>(</mo><mi>a</mi>", 0, 0, "stretchy symmetric")]
    [InlineData("<mo>∑</mo><mi>a</mi>", 3, 3, "symmetric large movable")]
    [InlineData("<mo>∫</mo><mi>a</mi>", 3, 3, "symmetric large")]
    [InlineData("<mi>a</mi><mo>→</mo><mi>b</mi>", 5, 5, "stretchy horizontal")]
    [InlineData("<mi>a</mi><mo>,</mo><mi>b</mi>", 0, 3, "")]
    // Unknown operators
    [InlineData("<mi>a</mi><mo>x</mo><mi>b</mi>", 5, 5, "")]
    [InlineData("<mi>a</mi><mo>ab</mo><mi>b</mi>", 5, 5, "")]
    // The attributes have more weight than the dictionary.
    [InlineData("<mo stretchy=\"false\" symmetric=\"false\">(</mo><mi>a</mi>", 0, 0, "")]
    [InlineData("<mi>a</mi><mo stretchy=\"true\">+</mo><mi>b</mi>", 4, 4, "stretchy")]
    [InlineData("<mo largeop=\"TRUE\" movablelimits=\"x\">(</mo><mi>a</mi>", 0, 0, "stretchy symmetric large")]
    public void DictionaryDefinesOperators(string markup, int leadingSpace, int trailingSpace, string properties)
    {
        const double UnitsPerFontSize = 18;
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument("<math>" + markup + "</math>", TestContext.Current.CancellationToken).Document;
        var element = document.QuerySelector("mo")!;
        var result = new FormulaOperator(element, element.TextContent);
        (string Name, bool HasProperty)[] all =
        [
            ("stretchy", result.IsStretchy),
            ("symmetric", result.IsSymmetric),
            ("large", result.IsLarge),
            ("movable", result.HasMovableLimits),
            ("horizontal", result.IsStretchy && !result.IsVertical),
        ];
        Assert.Equal(properties, string.Join(' ', all.Where(static item => item.HasProperty).Select(static item => item.Name)));
        Assert.Equal(leadingSpace / UnitsPerFontSize, result.LeadingSpace, 0.0001);
        Assert.Equal(trailingSpace / UnitsPerFontSize, result.TrailingSpace, 0.0001);
    }
}
