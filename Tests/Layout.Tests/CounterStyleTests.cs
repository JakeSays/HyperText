using Xunit;

namespace HyperText.Layout.Tests;

// Texts for the numbers of lists with the rule "@counter-style"
public sealed class CounterStyleTests
{
    // Sizes of a calculation relate to the usual font of the user, because the rule does not belong
    // to an element.
    [Theory]
    [InlineData("system: extends upper-roman; range: calc(2 - sign(1em - 1px)) calc(5 + sign(1em - 1px))", "I", "VI", "7")]
    [InlineData("system: extends decimal; pad: calc(1 + sign(1em - 1px)) '0'", "01", "06", "07")]
    [InlineData("system: fixed calc(5 + sign(1em - 1px)); symbols: a b", "1", "a", "b")]
    [InlineData("system: additive; additive-symbols: calc(5 + sign(1em - 1px)) x, 1 i", "i", "x", "xi")]
    public void CalculationsHaveSizes(string descriptors, string first, string sixth, string seventh)
    {
        using var page = new UpdatedPage("", $"@counter-style a {{ {descriptors} }}");
        var styles = page.Tree.CounterStyles;
        var style = styles.GetStyle("a");

        Assert.Equal(first, styles.CreateText(style, 1));
        Assert.Equal(sixth, styles.CreateText(style, 6));
        Assert.Equal(seventh, styles.CreateText(style, 7));
    }
}
