using Xunit;

namespace HyperText.Layout.Tests;

// The areas of the layout. Each file contains chosen documents for the rules of one area, and
// random ones for their combinations.
public sealed class LayoutRuleTests
{
    [Theory]
    [InlineData("DirectionRules.txt")]
    [InlineData("FieldRules.txt")]
    [InlineData("FlexboxRules.txt")]
    [InlineData("FloatRules.txt")]
    [InlineData("JustifiedTextRules.txt")]
    [InlineData("LineBreakRules.txt")]
    [InlineData("LineRules.txt")]
    [InlineData("ListRules.txt")]
    [InlineData("MovedBoxRules.txt")]
    [InlineData("PositionRules.txt")]
    [InlineData("TableRules.txt")]
    public void PlacesAreThoseOfChrome(string file)
    {
        ElementPlaces.CheckFile(file, includesTexts: true);
    }
}
