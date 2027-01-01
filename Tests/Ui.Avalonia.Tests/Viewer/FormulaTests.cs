using System.Threading.Tasks;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

public sealed class FormulaTests
{
    // A single letter looks like a slanted one of the alphabet for formulas, and the search still
    // finds it.
    [Theory]
    [InlineData("<math><mi>x</mi></math> x", "x", 2)]
    [InlineData("<math><mi>ab</mi></math>", "ab", 1)]
    [InlineData("<math><mfrac><mn>1</mn><mn>2</mn></mfrac></math>", "12", 0)]
    public Task SearchFindsTextInFormulas(string markup, string text, int expected)
    {
        return ViewerWindow.Run(markup, window =>
        {
            window.Viewer.Find(text, false);
            Assert.Equal(expected, window.Viewer.MatchCount);
        });
    }

    [Theory]
    [InlineData("<math><mi>ab</mi><mo>+</mo><mn>1</mn></math>", "ab+1")]
    [InlineData("<p>a <math><msup><mi>x</mi><mn>2</mn></msup></math> b</p>", "a x^2 b")]
    [InlineData("a<math display='block'><mfrac><mn>1</mn><mn>2</mn></mfrac></math>b", "a\n1/2\nb")]
    [InlineData("<p style='user-select: none'>a <math><mi>x</mi></math></p>b", "b")]
    public Task SelectedTextContainsFormula(string markup, string expected)
    {
        return ViewerWindow.Run(markup, window =>
        {
            window.Viewer.SelectAll();
            Assert.Equal(expected, window.Viewer.SelectedText.ReplaceLineEndings("\n"));
        });
    }
}
