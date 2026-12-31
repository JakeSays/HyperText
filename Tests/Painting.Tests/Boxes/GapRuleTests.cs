using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HyperText.Dom;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style.Environment;
using HyperText.Style.Selectors;
using Xunit;

namespace HyperText.Painting.Tests.Boxes;

// The lines between the columns and rows of grids and flexboxes. Chrome draws them at the same
// places.
public sealed class GapRuleTests
{
    private const string Grid = "display: grid; width: 90px; grid-template-columns: 40px 40px; gap: 10px; ";
    private const string Flexbox = "display: flex; flex-wrap: wrap; width: 100px; gap: 10px; ";
    private const string ColumnRule = "column-rule: 2px solid red; ";
    private const string RowRule = "row-rule: 4px solid blue; ";
    private const string Items = "<p></p><p></p><p></p><p></p>";
    private const string WideItem = "<p style='grid-column: span 2'></p><p></p><p></p>";

    // Each rule is in the middle of its gap, and those between rows are on top. By default, only an
    // item that covers the gap interrupts a rule.
    [Theory]
    [InlineData(ColumnRule + RowRule, Items, "red 44,0 46,50; blue 0,23 90,27")]
    [InlineData(ColumnRule + RowRule + "rule-overlap: column-over-row", Items, "blue 0,23 90,27; red 44,0 46,50")]
    [InlineData(ColumnRule, WideItem, "red 44,30 46,50")]
    [InlineData(ColumnRule + "column-rule-break: none", WideItem, "red 44,0 46,50")]
    [InlineData(ColumnRule + "column-rule-break: intersection", Items, "red 44,0 46,20; red 44,30 46,50")]
    [InlineData(RowRule + "row-rule-break: intersection", WideItem, "blue 0,23 40,27; blue 50,23 90,27")]
    [InlineData(ColumnRule + "column-rule-visibility-items: between", "<p></p><p></p><p></p>", "red 44,0 46,20")]
    [InlineData(ColumnRule + "column-rule-visibility-items: around", "<p></p><p></p><p></p>", "red 44,0 46,50")]
    [InlineData(ColumnRule + "column-rule-inset: 5px", Items, "red 44,5 46,45")]
    [InlineData(ColumnRule + RowRule + "column-rule-break: intersection; column-rule-inset: overlap-join", Items, "red 44,0 46,27; red 44,23 46,50; blue 0,23 90,27")]
    [InlineData(ColumnRule + "direction: rtl", Items, "red 44,0 46,50")]
    [InlineData(ColumnRule + "grid-template-columns: repeat(auto-fit, 40px); width: 200px", "<p></p><p></p>", "red 44,0 46,20")]
    [InlineData("column-rule: 2px none red", Items, "")]
    [InlineData("column-rule: 0 solid red", Items, "")]
    [InlineData("column-rule: 2px solid transparent", Items, "")]
    public void GridsHaveRules(string style, string content, string expected)
    {
        Assert.Equal(expected, FindRules($"<div style='{Grid}{style}'>{content}</div>"));
    }

    // The gaps between items belong to a single line.
    [Theory]
    [InlineData(ColumnRule + RowRule, "red 49,0 51,20; blue 0,23 100,27")]
    [InlineData(ColumnRule + "column-rule-color: red, blue; width: 200px", "red 49,0 51,20; blue 104,0 106,20")]
    [InlineData(ColumnRule + "column-rule-color: red, blue; width: 155px; flex-direction: row-reverse", "blue 49,0 51,20; red 104,0 106,20")]
    [InlineData(RowRule + "height: 100px; align-content: space-between", "blue 0,48 100,52")]
    [InlineData(RowRule + "flex-wrap: wrap-reverse", "blue 0,23 100,27")]
    [InlineData(ColumnRule + "flex-direction: column; height: 50px", "red 49,0 51,50")]
    public void FlexboxesHaveRules(string style, string expected)
    {
        const string FlexItems = "<p style='width: 45px'></p><p style='width: 45px'></p><p style='width: 45px'></p>";
        Assert.Equal(expected, FindRules($"<div style='{Flexbox}{style}'>{FlexItems}</div>"));
    }

    // A box that continues in the next column counts all of its gaps, also the one at the end of
    // the column. That one is not visible.
    [Theory]
    [InlineData("display: grid")]
    [InlineData("display: flex; flex-direction: column")]
    [InlineData("display: flex; flex-wrap: wrap")]
    public void ListContinuesInNextColumn(string style)
    {
        const string Item = "<p style='width: 100px; height: 20px; margin: 0; break-inside: avoid'></p>";
        const string Colors = "red, repeat(auto, lime), blue";
        using var page = new DrawnPage($"""
            <div style="columns: 2; column-gap: 0; column-fill: auto; width: 200px; height: 80px">
              <div style="{style}; gap: 10px; row-rule: 10px solid; row-rule-color: {Colors}">{Item}{Item}{Item}{Item}{Item}</div>
            </div>
            """);

        Assert.Equal("rrrrrrrrrrbbbbbbbbbb", page.DescribeRow(2, 20));
        Assert.Equal("gggggggggg----------", page.DescribeRow(5, 20));
    }

    // Gaps of two lines that overlap form one place at which a rule can end.
    [Fact]
    public void RulesEndAtOverlappingGaps()
    {
        const string FlexItems = "<p style='width: 45px'></p><p style='width: 45px'></p><p style='width: 40px'></p><p style='width: 50px'></p>";
        Assert.Equal("blue 0,23 40,27; blue 55,23 100,27", FindRules($"<div style='{Flexbox}{RowRule}row-rule-break: intersection'>{FlexItems}</div>"));
    }

    // The list of colors starts again at its end, or repeats the part in the middle.
    [Theory]
    [InlineData("red, blue", "red blue red blue red")]
    [InlineData("repeat(2, red), blue", "red red blue red red")]
    [InlineData("lime, repeat(auto, red, blue), lime", "lime red blue red lime")]
    [InlineData("repeat(auto, red), repeat(2, blue, lime)", "red blue lime blue lime")]
    [InlineData("lime, repeat(auto, red), repeat(10000000, blue)", "lime blue blue blue blue")]
    public void ColorsRepeat(string colors, string expected)
    {
        const string SixColumns = "display: grid; grid-template-columns: repeat(6, 10px); gap: 5px; column-rule: 1px solid; column-rule-color: ";
        var rules = FindRules($"<div style='{SixColumns}{colors}'><p></p></div>");
        Assert.Equal(expected, string.Join(' ', rules.Split("; ").Select(static rule => rule[..rule.IndexOf(' ', StringComparison.Ordinal)])));
    }

    [Fact]
    public void LargeGridsLackRules()
    {
        const string Markup = $"<div style='{Grid}{ColumnRule}'>{Items}</div>";
        Assert.Equal("red 44,0 46,50", FindRules(Markup, new RenderingLimits(maximumRuledCellCount: 8)));
        Assert.Empty(FindRules(Markup, new RenderingLimits(maximumRuledCellCount: 7)));
        const string Huge = "display: grid; grid-template-rows: repeat(10000000, 1px); row-rule: 1px solid red";
        Assert.Empty(FindRules($"<div style='{Huge}'><p style='grid-row: 1 / -1'></p></div>"));
    }

    [Fact]
    public void ChangedStylesUpdateRules()
    {
        var document = Parse($"<div style='{Grid}'>{Items}</div>");
        using var renderer = CreateRenderer(document, null);
        Assert.Empty(FindRules(renderer));
        document.QuerySelector("div")!.SetAttribute(HtmlAttribute.Style, Grid + ColumnRule);
        Assert.Equal("red 44,0 46,50", FindRules(renderer));
        document.QuerySelector("div")!.SetAttribute(HtmlAttribute.Style, Grid + RowRule);
        Assert.Equal("blue 0,23 90,27", FindRules(renderer));
    }

    private static string FindRules(string markup, RenderingLimits? limits = null)
    {
        using var renderer = CreateRenderer(Parse(markup), limits);
        return FindRules(renderer);
    }

    private static string FindRules(PageRenderer renderer)
    {
        const int Width = 800;
        const int Height = 600;
        var size = new PhysicalSize(LayoutUnit.FromPixels(Width), LayoutUnit.FromPixels(Height));
        var rules = new List<string>();
        foreach (var step in renderer.Render(size, size, TestContext.Current.CancellationToken).DisplayList.Steps)
        {
            if (step is FillStep { Fill: SolidFill { Color: var color } } fill && color != PaintColor.White)
            {
                var rect = fill.Shape.Rect;
                rules.Add(string.Create(CultureInfo.InvariantCulture, $"{FindName(color)} {rect.Left},{rect.Top} {rect.Right},{rect.Bottom}"));
            }
        }

        return string.Join("; ", rules);
    }

    private static string FindName(PaintColor color)
    {
        if (color.Channels.X > 0)
        {
            return "red";
        }

        return color.Channels.Y > 0
            ? "lime"
            : "blue";
    }

    private static PageRenderer CreateRenderer(Document document, RenderingLimits? limits)
    {
        return new PageRenderer(document, new StyleEnvironment(new MediaEnvironment(), fonts: PageRenderer.CreateMeasurer()), limits: limits);
    }

    private static Document Parse(string markup)
    {
        const string StyleSheet = "<style>body { margin: 0 } p { margin: 0; height: 20px }</style>";
        return new HtmlParser(new HtmlParserOptions())
            .ParseDocument("<!DOCTYPE html>" + StyleSheet + markup, TestContext.Current.CancellationToken)
            .Document;
    }
}
