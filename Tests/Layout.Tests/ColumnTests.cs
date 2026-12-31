using System;
using System.Linq;
using Xunit;

namespace HyperText.Layout.Tests;

public sealed class ColumnTests
{
    // The first lines show one part of the layout in columns or of the containment each, and the
    // others are random.
    [Fact]
    public void ColumnsAreLikeInChrome()
    {
        ElementPlaces.CheckFile("Columns.txt");
    }

    // Chrome never finishes most of these documents. In some, the height of the columns depends on
    // their content and the other way around. In others, a row of columns is higher than the column
    // around it.
    [Theory]
    [InlineData("<div style='columns: 3; height: 50px'><div style='padding: 3px 7px; column-height: 100px'></div></div>")]
    [InlineData("<div style='columns: 2'><div style='column-height: 100px; border: 2px solid'></div></div>")]
    [InlineData("<div style='column-height: 25px'><div style='column-height: 50px; border-bottom: 3px solid'></div></div>")]
    [InlineData("<body style='columns: 60px 3'><div style='column-height: 25px'>ccc xxxx c yy cccccc ccc yyyyy cccccc aaaaaa</div>")]
    [InlineData("<div style='columns: 3'><div style='column-height: 25px'>zzz bbb aaaaa yyyyyyy aaaa zzzzzzz aaaaa</div></div>")]
    [InlineData("<body style='columns: 3'><small style='padding: 10px'><div style='break-inside: avoid; min-height: stretch'></div></small>")]
    [InlineData("<body style='columns: 150px'><div style='column-height: 50px; font-size: 30px'><pre></pre><br>xx aaaa ccccc y</div>")]
    [InlineData("<div style='columns: 2; height: 1px; column-fill: auto'><table style='border-collapse: collapse'><td style='border: 3px solid'>x</table></div>")]
    [InlineData("<div style='columns: 2; height: 0; column-fill: auto'><table style='border-collapse: collapse'><td style='border: 3px solid'>x</table></div>")]
    public void LayoutAlwaysEnds(string html)
    {
        Assert.NotEmpty(ElementPlaces.Describe(html));
    }

    // The floating box continues in the next column. A line in a box without breaks cannot follow
    // it.
    [Fact]
    public void LineInUnbreakableBoxStaysInColumn()
    {
        const string Html = "<div style='columns: 2; column-gap: 0; width: 100px; column-fill: auto; height: 100px'><p style='margin: 0; height: 90px'></p>"
            + "<b style='float: left; width: 10px; height: 20px'></b><h1 style='margin: 0; contain: size'><br clear=left></h1></div>";
        Assert.EndsWith("h1 [8 98 50 0]", ElementPlaces.Describe(Html), StringComparison.Ordinal);
    }

    // Every level finds the best height for its columns with several attempts, whose number must
    // not multiply endlessly.
    [Theory]
    [InlineData("columns: 2")]
    [InlineData("columns: 2; column-fill: auto; height: 50px")]
    [InlineData("columns: 3; column-height: 30px")]
    [InlineData("columns: 2; padding: 1px; break-inside: avoid")]
    public void NestedColumnsAreFast(string style)
    {
        const int Depth = 30;
        var start = string.Concat(Enumerable.Repeat($"<div style=\"{style}\">", Depth));
        Assert.NotEmpty(ElementPlaces.Describe(start + "aaa bbb ccc ddd eee"));
    }

    // The last column contains everything beyond the limit, and forced breaks do not matter in it.
    [Fact]
    public void LastColumnContainsRest()
    {
        const string Html = "<div style='columns: 2; width: 100px; column-gap: 0; column-fill: auto; height: 20px'>"
            + "<p style='margin: 0; height: 60px'></p><h1 style='margin: 0; height: 20px; break-before: column'></h1></div>";
        Assert.EndsWith("p [8 8 150 20]; h1 [158 8 50 20]", ElementPlaces.Describe(Html), StringComparison.Ordinal);
        Assert.EndsWith("p [8 8 100 40]; h1 [58 48 50 20]", ElementPlaces.Describe(Html, 1), StringComparison.Ordinal);
    }
}
